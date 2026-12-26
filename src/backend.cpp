#include <QUrl>
#include <QDirIterator>
#include <QGuiApplication>
#include <X11/keysym.h>
#include "backend.h"
#include "visuals.h"
#include <QJsonDocument>
#include <QJsonArray>
#include <QDateTime>
#include <QCoreApplication>
#include <QStandardPaths>
#include <QProcess>
#include <QFile>
#include <QDir>
#include <QVersionNumber>
#include <LayerShellQt/Window>
#include <X11/Xutil.h>
#include <X11/extensions/Xdamage.h>
#include <X11/extensions/Xfixes.h>
#include <algorithm>

struct Backend::Input {
    Display *display = XOpenDisplay(nullptr);
    Window game = 0;
    Window menuGame = 0;
    bool kDown = true, leftDown = true, rightDown = true;
    bool upDown = true, downDown = true;
    Damage damage = 0;
    int base = 0;
    bool supported = false;
    GameplayGate gate;
    WorldPanel panel;
    Window panelWindow = 0;
    bool cursorSupported = false;
    bool hidden = false;
    qint64 checkAt = 0;
    bool playing(qint64 now) {
        if (game && cursorSupported && now >= checkAt) {
            checkAt = now + 80;
            auto *cursor = XFixesGetCursorImage(display);
            hidden = cursor && cursor->width && cursor->height &&
                std::none_of(cursor->pixels, cursor->pixels + size_t(cursor->width)*cursor->height,
                             [](unsigned long pixel) { return pixel & 0xff000000UL; });
            if (cursor) XFree(cursor);
        }
        return gate.update(game != 0, hidden, now);
    }
    Input() {
        int error;
        int event;
        if (display) cursorSupported = XFixesQueryExtension(display,&event,&error);
        if (display) supported = XDamageQueryExtension(display,&base,&error);
    }
    ~Input() { if (display) XCloseDisplay(display); }
};

Backend::Backend() {
    sessionStart=QDateTime::currentSecsSinceEpoch();
    program = qEnvironmentVariable("CELESTIAL_LAUNCHER");
    if (program.isEmpty()) program = QStandardPaths::findExecutable("mcpelauncher-client");
    if (!QFileInfo(program).isExecutable()) program.clear();
    timer.setTimerType(Qt::PreciseTimer);
    connect(&timer,&QTimer::timeout,this,&Backend::sample);
}
Backend::~Backend() { delete input; }
void Backend::configure(QWindow *window, bool interactive) {
    if (QGuiApplication::platformName() != "wayland") return;
    using Layer = LayerShellQt::Window;
    auto *layer = Layer::get(window);
    layer->setLayer(Layer::LayerOverlay);
    layer->setAnchors(Layer::Anchors(Layer::AnchorLeft) | Layer::AnchorTop);
    layer->setScope(interactive ? "celestial-menu" : "celestial-hud");
    layer->setExclusiveZone(-1);
    layer->setKeyboardInteractivity(interactive ? Layer::KeyboardInteractivityExclusive : Layer::KeyboardInteractivityNone);
    layer->setWantsToBeOnActiveScreen(true);
}
QString Backend::gameDirectory(const QDir &versions) {
    QVersionNumber newest;
    QString selected;
    for (const auto &name : versions.entryList(QDir::Dirs | QDir::NoDotAndDotDot)) {
        auto version = QVersionNumber::fromString(name);
        const auto path = versions.filePath(name);
        if (version > newest && QDir(path + "/assets").exists() &&
            QFileInfo(path + "/lib/" + QSysInfo::currentCpuArchitecture() + "/libminecraftpe.so").isFile()) {
            newest = version;
            selected = path;
        }
    }
    return selected;
}

QString Backend::gameVersion() const {
    const auto data = QStandardPaths::writableLocation(QStandardPaths::GenericDataLocation);
    return QFileInfo(gameDirectory(QDir(data + "/mcpelauncher/versions"))).fileName();
}

void Backend::launch(int cape, const QString &names, const QString &effects, bool customCrosshair) {
    if (!ready()) {
        status = "Install Minecraft Bedrock Launcher or set CELESTIAL_LAUNCHER to its executable and restart.";
        emit changed();
        return;
    }
    const auto data = QStandardPaths::writableLocation(QStandardPaths::GenericDataLocation) + "/mcpelauncher";
    const auto game = gameDirectory(QDir(data + "/versions"));
    if (game.isEmpty()) {
        status = "No compatible game installed. Download a version in Minecraft Bedrock Launcher first.";
        emit changed();
        return;
    }
    const auto selected=QJsonDocument::fromJson(effects.toUtf8()).object();
    const bool optionsOk=applyOptions(data+"/games/com.mojang",selected);
    const bool capeOk = applyCape(game,data,cape,selected);
    const bool crosshairOk = capeOk && setCustomCrosshair(customCrosshair);
    const bool chatOk = capeOk && writeChatUi(data+"/games/com.mojang/development_resource_packs/CelestialCapes",names);
    QProcess p;
    auto root=QCoreApplication::applicationDirPath();
    QString mods=root+"/cape-mod";
    if (!QFile::exists(mods+"/libcelestial.so")) mods=root+"/../share/celestial/cape-mod";
    QStringList arguments{"-dg",game,"-dd",data};
    const bool live=capeOk && QFile::exists(mods+"/libcelestial.so") && selectCape(cape);
    if (live) arguments << "-m" << mods;
    p.setArguments(arguments);
    p.setProgram(program);
    auto env = QProcessEnvironment::systemEnvironment();
    if (live) env.insert("CELESTIAL_CAPE_FILE",capeFile());
    glintFile.clear();
    fireFile.clear();
    const auto path=capeFile()+".glint";
    if(live && Visuals::prepareGlint(game,data+"/games/com.mojang",selected["glint"].toInt(),path)){
        glintFile=path;
        env.insert("CELESTIAL_GLINT_FILE",path);
        env.insert("CELESTIAL_GLINT_RESULT",path+".result");
    }
    const auto firePath=capeFile()+".fire";
    if(live && Visuals::prepareFire(game,data+"/games/com.mojang",selected["fire"].toInt()==1,firePath)){
        fireFile=firePath;
        env.insert("CELESTIAL_FIRE_FILE",fireFile);
        env.insert("CELESTIAL_FIRE_RESULT",fireFile+".result");
    }
    env.insert("SDL_VIDEODRIVER","x11");
    env.insert("GLFW_PLATFORM","x11");
    p.setProcessEnvironment(env);
    if (p.startDetached()) {
        sessionStart=QDateTime::currentSecsSinceEpoch();
        monitor(true);
        if (!optionsOk) { status="Could not apply camera settings. Check Bedrock options."; emit changed(); }
        else if (!live) { status = "Could not update cape or visual effects. Check Global Resources."; emit changed(); }
        else if (!crosshairOk) { status="Could not update the Bedrock crosshair."; emit changed(); }
        else if (!chatOk) { status = "Could not save chat badge settings."; emit changed(); }
    }
    else { status = p.errorString(); emit changed(); }
}
int Backend::memoryUsage() const {
    QFile file("/proc/meminfo");
    if (!file.open(QIODevice::ReadOnly)) return -1;
    qint64 total=0, available=-1;
    for (const auto &line : file.readAll().split('\n')) {
        if (line.startsWith("MemTotal:")) total=line.simplified().split(' ').value(1).toLongLong();
        if (line.startsWith("MemAvailable:")) available=line.simplified().split(' ').value(1).toLongLong();
    }
    if (total<=0 || available<0 || available>total) return -1;
    return qRound(100.0*(total-available)/total);
}
void Backend::monitor(bool on) {
    emit gameClosed();
    timer.stop();
    delete input;
    input = nullptr;
    active = gameFocused = worldPanel = false;
    keys=peak=left=right=seconds=0;
    fps=-1;
    l={}; r={}; frames={};
    status.clear();
    if (on) {
        input = new Input;
        if (!input->display) status = "XWayland unavailable. The HUD needs an X11 game window.";
        else if (!input->cursorSupported) status = "The gameplay HUD requires XFixes.";
        else {
            elapsed.start();
            timer.start(150);
            status = "HUD ready • Join a world to see your modules";
        }
    }
    emit changed();
}

// A game window can close between the focus query and the next X request.
static int ignoreClosedWindow(Display *, XErrorEvent *) { return 0; }
static bool minecraft(Display *d, Window w) {
    if (w <= PointerRoot) return false;
    XClassHint hint{};
    if (!XGetClassHint(d,w,&hint)) return false;
    QString name = QString::fromLatin1(hint.res_class).toLower();
    XFree(hint.res_name);
    XFree(hint.res_class);
    return name=="minecraft" || name=="mcpelauncher-client" || name=="minecraftpe" ||
        name=="minecraft bedrock edition" || name=="com.mojang.minecraftpe" ||
        name==qEnvironmentVariable("CELESTIAL_GAME_CLASS","mcpelauncher").toLower();
}
void Backend::sample() {
    auto &i = *input;
    auto d = i.display;
    auto previous = XSetErrorHandler(ignoreClosedWindow);
    Window w;
    int revert;
    XGetInputFocus(d,&w,&revert);
    const auto now = elapsed.elapsed();
    const Window game = w == i.game ? w : (minecraft(d,w) ? w : 0);
    if (game != i.game) {
        i.game = game;
        i.checkAt = 0;
        i.gate = {};
    }
    gameFocused = game != 0;
    const bool playing = i.playing(now);
    char state[32]{};
    auto down = [&](KeySym symbol) {
        const int code = XKeysymToKeycode(d,symbol);
        return code && (state[code/8] & (1 << (code%8)));
    };
    if (game && (active || playing)) XQueryKeymap(d,state);
    if (game) {
        if (game != i.panelWindow) {
            i.panelWindow = game;
            i.panel = {};
        }
        const bool shortcut = active && (down(XK_e) || down(XK_t) || down(XK_Return)
            || down(XK_KP_Enter) || down(XK_slash) || down(XK_KP_Divide));
        worldPanel = i.panel.update(active,playing,shortcut,now);
    }
    int skip = 0, volume = 0;
    bool openMenu = false;
    bool closeMenu = false;
    if (playing != active) {
        active = playing;
        i.kDown = i.leftDown = i.rightDown = true;
        i.upDown = i.downDown = true;
        if (i.damage) XDamageDestroy(d,i.damage);
        i.damage = active && i.supported ? XDamageCreate(d,w,XDamageReportRawRectangles) : 0;
        keys=left=right=0;
        fps=-1;
        l={}; r={}; frames={};
        timer.setInterval(active ? 8 : 100);
    }
    seconds=now/1000;
    while (XPending(d)) {
        XEvent event;
        XNextEvent(d,&event);
        if ((event.type == DestroyNotify || event.type == UnmapNotify) &&
            i.menuGame && event.xany.window == i.menuGame) {
            closeMenu = true;
            i.menuGame = 0;
        }
        if (i.damage && event.type==i.base+XDamageNotify) {
            auto *update=reinterpret_cast<XDamageNotifyEvent*>(&event);
            if (update->damage==i.damage && !update->more) frames.sample(now,true);
        }
    }
    if (active) {
        const int k = XKeysymToKeycode(d, XK_k);
        const bool pressed = state[k/8] & (1 << (k%8));
        if (pressed && !i.kDown) {
            // Recheck on the key edge in case chat opened since the last cursor sample.
            i.checkAt = 0;
            if (i.playing(now)) {
                XSelectInput(d,w,StructureNotifyMask);
                i.menuGame = w;
                openMenu = true;
            }
        }
        i.kDown = pressed;
        const bool prev = down(XK_Left), next = down(XK_Right);
        if (prev != next && ((prev && !i.leftDown) || (next && !i.rightDown))) {
            i.checkAt = 0;
            if (i.playing(now)) skip = next ? 1 : -1;
        }
        i.leftDown = prev;
        i.rightDown = next;
        const bool louder = down(XK_Up), quieter = down(XK_Down);
        if (louder != quieter && ((louder && !i.upDown) || (quieter && !i.downDown))) {
            i.checkAt = 0;
            if (i.playing(now)) volume = louder ? 1 : -1;
        }
        i.upDown = louder;
        i.downDown = quieter;
        int mask=0,bit=1;
        for (auto symbol : {XK_w,XK_a,XK_s,XK_d,XK_space}) {
            int code=XKeysymToKeycode(d,symbol);
            if (state[code/8] & (1<<(code%8))) mask |= bit;
            bit <<= 1;
        }
        Window root,child;
        int x,y,a,b;
        unsigned buttons=0;
        XQueryPointer(d,w,&root,&child,&x,&y,&a,&b,&buttons);
        if (buttons & Button1Mask) mask |= 32;
        if (buttons & Button3Mask) mask |= 64;
        if (down(XK_Control_L) || down(XK_Control_R)) mask |= 128;
        if (down(XK_Shift_L) || down(XK_Shift_R)) mask |= 256;
        left=l.sample(now,(mask & ~keys) & 32);
        right=r.sample(now,(mask & ~keys) & 64);
        peak=std::max(peak,left);
        keys=mask;
        fps=i.damage ? frames.sample(now,false) : -1;
    }
    XSetErrorHandler(previous);
    if (closeMenu) emit gameClosed();
    if (openMenu) emit menuRequested();
    else if (!closeMenu) {
        if (skip) emit trackRequested(skip);
        if (volume) emit volumeRequested(volume);
    }
    emit changed();
}


QVariantMap Backend::folderTracks(const QUrl &folder) const {
    QVariantMap tracks;
    if (!folder.isLocalFile()) return tracks;
    QDir root(folder.toLocalFile());
    QDirIterator files(root.path(), {"*.ogg"}, QDir::Files, QDirIterator::Subdirectories);
    while (files.hasNext()) {
        const auto path = files.next();
        tracks.insert(root.relativeFilePath(path), QUrl::fromLocalFile(path));
    }
    return tracks;
}

QVariantMap Backend::musicLibrary() const {
    const auto data = QStandardPaths::writableLocation(QStandardPaths::GenericDataLocation);
    const auto game = gameDirectory(QDir(data + "/mcpelauncher/versions"));
    QVariantMap tracks;
    if (game.isEmpty()) return tracks;
    for (const auto &pack : {"vanilla", "vanilla_music"}) {
        QDir root(game+"/assets/assets/resource_packs/"+pack+"/sounds/music");
        tracks.insert(folderTracks(QUrl::fromLocalFile(root.absolutePath())));
    }
    return tracks;
}

QVariantMap Backend::trackCatalog() const {
    QVariantMap catalog;
    QFile data(":/tracks.tsv");
    if (!data.open(QIODevice::ReadOnly)) return catalog;
    while (!data.atEnd()) {
        const auto fields = QString::fromUtf8(data.readLine()).trimmed().split('\t');
        if (fields.size()==4)
            catalog.insert(fields[0],QVariantMap{{"title",fields[1]},{"artist",fields[2]},
                {"cover","qrc:/covers/"+fields[3]+".jpg"}});
    }
    return catalog;
}

bool Backend::latestServerJoin(const QDir &history,qint64 since,bool *lower) {
    if(lower)*lower=false;
    qint64 latest=0;
    bool server=false;
    for(const auto &name:history.entryList({"*.json"},QDir::Files|QDir::NoSymLinks)){
        QFile file(history.filePath(name));
        if(!file.open(QIODevice::ReadOnly) || file.size()>1048576)return false;
        const auto entries=QJsonDocument::fromJson(file.readAll()).object().value("entries");
        if(!entries.isArray())return false;
        for(const auto &entry:entries.toArray()){
            const auto item=entry.toObject();
            const auto time=item["lastSuccessfulJoinTimeEpochSeconds"].toInteger();
            if(time<since || time<latest)continue;
            const auto type=item["target"].toObject().value("type").toString();
            server=time>latest && (type=="Experience" || type=="Server" || type=="ExternalServer" || type=="FeaturedServer");
            const auto name=item["displayName"].toString().toLower();
            if(lower)*lower=server && (name.contains("mineville") || name.contains("zeqa") ||
                item["target"].toObject().value("experienceId").toString()=="99ba16bb-2576-44b9-b9d6-50a85f43e6ad");
            latest=time;
        }
    }
    return server && latest<=QDateTime::currentSecsSinceEpoch();
}

QString Backend::serverSession() const {
    const auto data=QStandardPaths::writableLocation(QStandardPaths::GenericDataLocation);
    bool lower=false;
    if(!latestServerJoin(QDir(data+"/mcpelauncher/games/com.mojang/minecraftpe/recentlyPlayed"),sessionStart,&lower))return {};
    return lower?"mineville":"server";
}
