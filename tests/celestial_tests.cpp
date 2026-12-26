#include <QQuickItem>
#include <QQmlExpression>
#include <QtTest>
#include <QQmlApplicationEngine>
#include <QQmlContext>
#include <QQuickWindow>
#include <QQuickStyle>
#include "backend.h"
#include "visuals.h"
#include "../runtime/glint.h"
#include "../runtime/fire.h"

class Tests : public QObject {
    Q_OBJECT
private slots:
    void serverHistory(){
        QTemporaryDir history;
        QDir dir(history.path());
        QVERIFY(!Backend::latestServerJoin(dir,100));
        QFile file(dir.filePath("profile.json"));
        QVERIFY(file.open(QIODevice::WriteOnly));
        file.write(R"({"entries":[{"displayName":"Mineville 3PP","target":{"type":"Experience"},"lastSuccessfulJoinTimeEpochSeconds":120},{"target":{"type":"LocalWorld"},"lastSuccessfulJoinTimeEpochSeconds":110}]})");
        file.close();
        bool lower=false;
        QVERIFY(Backend::latestServerJoin(dir,100,&lower));
        QVERIFY(lower);
        QVERIFY(!Backend::latestServerJoin(dir,121));
        QVERIFY(file.open(QIODevice::WriteOnly|QIODevice::Truncate));
        file.write(R"({"entries":[{"target":{"type":"Server"},"lastSuccessfulJoinTimeEpochSeconds":120},{"target":{"type":"LocalWorld"},"lastSuccessfulJoinTimeEpochSeconds":130}]})");
        file.close();
        QVERIFY(!Backend::latestServerJoin(dir,100));
    }
    void texturePacks() {
        QTemporaryDir temp;
        QVERIFY(temp.isValid());
        auto old=qgetenv("XDG_DATA_HOME");
        auto restore=qScopeGuard([&]{
            if(old.isNull())qunsetenv("XDG_DATA_HOME");
            else qputenv("XDG_DATA_HOME",old);
        });
        qputenv("XDG_DATA_HOME",temp.path().toUtf8());
        QCOMPARE(QStandardPaths::writableLocation(QStandardPaths::GenericDataLocation),temp.path());
        const QString base=temp.path()+"/mcpelauncher/games/com.mojang/";
        QVERIFY(QDir().mkpath(base+"minecraftpe"));
        QFile prefs(base+"minecraftpe/global_resource_packs.json");
        QVERIFY(prefs.open(QIODevice::WriteOnly));
        prefs.write(R"([{"pack_id":"other","version":[1,0,0]}])");
        prefs.close();
        const auto file=temp.path()+"/Sample.mcpack";
        auto create=[&](QString type){
            return QProcess::execute("python3",{"-c",R"(
import sys,json,zipfile
with zipfile.ZipFile(sys.argv[1],"w") as z:
    z.writestr("sample/manifest.json",json.dumps({"header":{"uuid":"392b7d2e-9282-4085-935f-11621e829439","name":"Sample","version":[1,0,1]},"modules":[{"type":sys.argv[2]}]}))
    z.writestr("sample/textures/test.txt","texture")
)",file,type});
        };
        Backend backend;
        auto url=QUrl::fromLocalFile(file);
        QCOMPARE(create("data"),0);
        QVERIFY(!backend.importTexturePack(url).isEmpty());
        QVERIFY(backend.texturePacks().isEmpty());
        QCOMPARE(create("resources"),0);
        QCOMPARE(backend.importTexturePack(url),QString());
        QVERIFY(!backend.importTexturePack(url).isEmpty());
        QCOMPARE(backend.texturePacks().size(),1);
        auto pack=backend.texturePacks().first().toMap();
        QCOMPARE(pack["name"].toString(),QString("Sample"));
        QCOMPARE(pack["description"].toString(),QString("No description provided."));
        QVERIFY(!pack["enabled"].toBool());
        auto id=pack["id"].toString();
        QCOMPARE(backend.toggleTexturePack(id,true),QString());
        QVERIFY(backend.texturePacks().first().toMap()["enabled"].toBool());
        QCOMPARE(backend.toggleTexturePack(id,false),QString());
        QVERIFY(prefs.open(QIODevice::ReadOnly));
        auto active=QJsonDocument::fromJson(prefs.readAll()).array();
        QCOMPARE(active.size(),1);
        QCOMPARE(active.first().toObject()["pack_id"].toString(),QString("other"));
        prefs.close();
        QCOMPARE(backend.installEclipse(),QString());
        QCOMPARE(backend.installEclipse(),QString());
        QCOMPARE(backend.texturePacks().size(),2);
        for (const auto &entry:backend.texturePacks())
            if (entry.toMap()["name"]!="Sample")
                QCOMPARE(entry.toMap()["description"].toString(),
                         QString("A clean PvP texture pack made to make your minigame experience more fun."));
        const QString eclipse="decfea67-63f4-4a99-bcbe-bba98b8fe715";
        QCOMPARE(backend.toggleTexturePack(eclipse,true),QString());
        QCOMPARE(backend.installSolar(),QString());
        QCOMPARE(backend.installSolar(),QString());
        QCOMPARE(backend.texturePacks().size(),3);
        const QString solar="de125d9a-51d8-48a3-b742-80fc970b9790";
        QCOMPARE(backend.texturePacks()[0].toMap()["id"].toString(),eclipse);
        QCOMPARE(backend.texturePacks()[1].toMap()["id"].toString(),solar);
        const QString button="02638ae3-3a47-4a5a-81da-2bd168deac82";
        QCOMPARE(backend.installButton(),QString());
        QCOMPARE(backend.installButton(),QString());
        QCOMPARE(backend.texturePacks().size(),4);
        QCOMPARE(backend.texturePacks()[2].toMap()["id"].toString(),button);
        QCOMPARE(backend.texturePacks()[0].toMap()["name"].toString(),QString("Celestial PvP · Eclipse"));
        QCOMPARE(backend.texturePacks()[2].toMap()["name"].toString(),QString("Celestial PvP · Button"));
        const auto buttonPreview=backend.packPreview(button);
        QCOMPARE(buttonPreview.size(),12);
        QCOMPARE(buttonPreview.at(1).toMap()["label"].toString(),QString("totem"));
        QCOMPARE(buttonPreview.at(6).toMap()["label"].toString(),QString("diamond sword"));
        for(const auto &item:buttonPreview.mid(1))
            QCOMPARE(QImage(item.toMap()["url"].toUrl().toLocalFile()).size(),QSize(16,16));
        for(auto key:{solar,eclipse,button}){
            auto samples=backend.packPreview(key);
            QCOMPARE(samples.size(),12);
            for(auto sample:samples)QVERIFY(!QImage(sample.toMap()["url"].toUrl().toLocalFile()).isNull());
        }
        for(const auto &entry:backend.texturePacks()){
            const auto info=entry.toMap();
            if(info["id"]==solar){
                QCOMPARE(info["name"].toString(),QString("Celestial PvP · Solar"));
                QVERIFY(info["description"].toString().contains("Spearmace"));
                QVERIFY(!info["enabled"].toBool());
            }
        }
        for(const auto &selected:{solar,button,id,eclipse,solar}){
            QCOMPARE(backend.toggleTexturePack(selected,true),QString());
            for(const auto &entry:backend.texturePacks()){
                const auto info=entry.toMap();
                QCOMPARE(info["enabled"].toBool(),info["id"].toString()==selected);
            }
        }
        QCOMPARE(backend.toggleTexturePack(solar,false),QString());
        QVERIFY(prefs.open(QIODevice::ReadOnly));
        QCOMPARE(QJsonDocument::fromJson(prefs.readAll()).array(),active);
        prefs.close();
        QFile manifest(base+"resource_packs/Celestial-Eclipse-decfea67/manifest.json");
        QVERIFY(manifest.open(QIODevice::ReadOnly));
        auto contents=QJsonDocument::fromJson(manifest.readAll()).object();
        manifest.close();
        auto header=contents["header"].toObject();
        header["version"]=QJsonArray{1,2,0};
        contents["header"]=header;
        QVERIFY(manifest.open(QIODevice::WriteOnly));
        manifest.write(QJsonDocument(contents).toJson());
        manifest.close();
        QVERIFY(backend.toggleTexturePack(eclipse,true).isEmpty());
        QCOMPARE(backend.installEclipse(),QString());
        QVERIFY(prefs.open(QIODevice::ReadOnly));
        const auto upgraded=QJsonDocument::fromJson(prefs.readAll()).array();
        prefs.close();
        const QJsonArray expectedVersion{1,2,1};
        QCOMPARE(upgraded.first().toObject()["version"].toArray(),expectedVersion);
        QCOMPARE(upgraded.last(),active.first());
        QCOMPARE(backend.toggleTexturePack(eclipse,false),QString());
        QVERIFY(prefs.open(QIODevice::ReadOnly));
        QCOMPARE(QJsonDocument::fromJson(prefs.readAll()).array(),active);
    }
    void installedVersions() {
        QTemporaryDir tmp;
        QDir versions(tmp.path());
        QVERIFY(Backend::gameDirectory(versions).isEmpty());
        for (auto name : {"1.21.9", "1.21.114.1", "1.22.0"}) {
            const auto base = versions.filePath(name);
            QVERIFY(versions.mkpath(base + "/assets"));
            if (QString(name) == "1.22.0") continue;
            const auto lib = base + "/lib/" + QSysInfo::currentCpuArchitecture();
            QVERIFY(versions.mkpath(lib));
            QVERIFY(QFile(lib + "/libminecraftpe.so").open(QIODevice::WriteOnly));
        }
        QCOMPARE(Backend::gameDirectory(versions), versions.filePath("1.21.114.1"));
    }
    void visuals() {
        QTemporaryDir temp;
        QDir root(temp.path());
        QVERIFY(root.mkpath("minecraftpe"));
        QFile file(root.filePath("minecraftpe/options.txt"));
        const QByteArray original="gfx_viewbobbing:1\r\ngfx_damagebobbing:0.65\r\nglint_speed:0.5\r\nother:x:y\r\n";
        QVERIFY(file.open(QIODevice::WriteOnly));
        file.write(original);
        file.close();
        const QJsonObject choices{{"bob",1},{"damage",1},{"speed",2}};
        QVERIFY(Backend::applyOptions(temp.path(),choices));
        QVERIFY(Backend::applyOptions(temp.path(),choices));
        QVERIFY(file.open(QIODevice::ReadOnly));
        QCOMPARE(file.readAll(),QByteArray("gfx_viewbobbing:0\r\ngfx_damagebobbing:0\r\nglint_speed:1\r\nother:x:y\r\n"));
        file.close();
        QVERIFY(!root.exists("development_behavior_packs"));
        QVERIFY(!root.exists("behavior_packs"));
        QVERIFY(Backend::applyOptions(temp.path(),{}));
        QVERIFY(file.open(QIODevice::ReadOnly));
        QCOMPARE(file.readAll(),original);
        file.close();
        QVERIFY(Backend::applyOptions(temp.path(),choices));
        QVERIFY(file.open(QIODevice::WriteOnly));
        file.write("gfx_viewbobbing:0\ngfx_damagebobbing:0\nglint_speed:0.8\n");
        file.close();
        QVERIFY(Backend::applyOptions(temp.path(),{}));
        QVERIFY(file.open(QIODevice::ReadOnly));
        QVERIFY(file.readAll().contains("glint_speed:0.8"));
    }
    void capePack() {
        QTemporaryDir temp;
        QDir root(temp.path());
        auto game=qEnvironmentVariable("CELESTIAL_TEST_GAME");
        if (game.isEmpty()) {
            game=temp.path();
            QString folder="assets/assets/resource_packs/vanilla_1.21.90/entity";
            QVERIFY(root.mkpath(folder));
            QFile player(root.filePath(folder+"/player.entity.json"));
            QVERIFY(player.open(QIODevice::WriteOnly));
            player.write(R"({"minecraft:client_entity":{"description":{"identifier":"minecraft:player","materials":{"cape":"entity_alphatest"},"geometry":{"cape":"geometry.cape"},"textures":{},"render_controllers":["original"]}}})");
        }
        const QString base=root.filePath("games/com.mojang/");
        QVERIFY(root.mkpath("games/com.mojang/minecraftpe"));
        QFile global(base+"minecraftpe/global_resource_packs.json");
        QVERIFY(global.open(QIODevice::WriteOnly));
        global.write(R"([{"pack_id":"other","version":[1,0,0]}])");
        global.close();
        auto active = [&] {
            global.open(QIODevice::ReadOnly);
            auto packs=QJsonDocument::fromJson(global.readAll()).array();
            global.close();
            return packs;
        };
        QImage previous;
        for (int design : {1,2,3,4,5,6}) {
            QVERIFY(Backend::applyCape(game,temp.path(),design));
            QCOMPARE(active().size(),2);
            QCOMPARE(active().last().toObject()["pack_id"].toString(),"other");
            const auto folder=base+"development_resource_packs/CelestialCapes/";
            QImage atlas(folder+"textures/entity/celestial_live.png");
            QCOMPARE(atlas.size(),QSize(1024,512));
            QVERIFY(previous!=atlas);
            previous=atlas;
            QFile definition(folder+"entity/player.entity.json");
            QVERIFY(definition.open(QIODevice::ReadOnly));
            const auto contents=definition.readAll();
            QVERIFY(contents.contains("query.is_local_player"));
            QVERIFY(!contents.contains("celestial_tap"));
        }
        if (game==temp.path()) {
            const QString folder="assets/assets/resource_packs/vanilla_1.21.90/render_controllers/";
            QVERIFY(root.mkpath(folder));
            QFile rc(root.filePath(folder+"player.render_controllers.json"));
            QVERIFY(rc.open(QIODevice::WriteOnly));
            rc.write(R"({"render_controllers":{"controller.render.player.third_person":{"geometry":"Geometry.default"}}})");
        }
        const QString pack=base+"development_resource_packs/CelestialCapes/";
        QVERIFY(QDir().mkpath(base+"resource_packs"));
        const auto old=base+"resource_packs/CelestialCapes";
        QVERIFY(QDir().rename(pack.chopped(1),old));
        QVERIFY(!Backend::refreshVisualPack(game,temp.path(),6,{}));
        QVERIFY(Backend::applyCape(game,temp.path(),6));
        QVERIFY(!QFile::exists(old));
        const auto original=active();
        QVERIFY(Backend::writeChatUi(pack,"Player"));
        QVERIFY(Visuals::setCrosshair(pack,true));
        QFile cursor(pack+"ui/hud_crosshair_overlay.json");
        QVERIFY(cursor.open(QIODevice::ReadOnly));
        const auto ui=QJsonDocument::fromJson(cursor.readAll()).object();
        QCOMPARE(ui["namespace"].toString(),QString("hud_crosshair"));
        QCOMPARE(ui["cursor_renderer"].toObject()["visible"],QJsonValue(false));
        cursor.close();
        const QString cursorTexture=pack+"textures/ui/cross_hair.png";
        QImage blank(cursorTexture);
        QCOMPARE(blank.size(),QSize(16,16));
        for(int i=0;i<256;++i)QCOMPARE(qAlpha(blank.pixel(i%16,i/16)),0);
        QVERIFY(Backend::refreshVisualPack(game,temp.path(),6,{{"block",1},{"fire",1},{"glint",3},{"hurt",2}}));
        const QDir blocks(pack+"textures/blocks");
        const auto flames=blocks.entryList({"*fire_*.png"},QDir::Files);
        QCOMPARE(flames.size(),FIRE_COUNT);
        for(const auto &name:flames){
            const QImage strip(blocks.filePath(name));
            QCOMPARE(strip.size(),QSize(16,name.contains("placeholder")?16:512));
            for(int frame=0;frame<strip.height();frame+=16){
                int visibleTips=0;
                for(int x=0;x<16;++x){
                    QCOMPARE(qAlpha(strip.pixel(x,frame+15)),255);
                    if(qAlpha(strip.pixel(x,frame+7))==255)++visibleTips;
                    for(int y=0;y<6;++y)QCOMPARE(qAlpha(strip.pixel(x,frame+y)),0);
                }
                // Keep a visible flicker even when the lower half is cropped.
                QVERIFY(visibleTips>=8);
            }
        }
        QCOMPARE(QImage(pack+"textures/misc/enchanted_actor_glint.png").size(),QSize(128,128));
        QVERIFY(QFile::exists(pack+"animations/celestial_guard.animation.json"));
        QFile player(pack+"entity/player.entity.json");
        QVERIFY(player.open(QIODevice::ReadOnly));
        const auto definition=player.readAll();
        player.close();
        QVERIFY(definition.contains("query.is_sneaking") && definition.contains("query.is_using_item"));
        QFile controller(pack+"render_controllers/player.render_controllers.json");
        QVERIFY(controller.open(QIODevice::ReadOnly));
        const auto controllers=QJsonDocument::fromJson(controller.readAll()).object()["render_controllers"].toObject();
        const auto tint=controllers["controller.render.player.third_person"].toObject()["is_hurt_color"].toObject();
        QCOMPARE(tint["r"].toDouble(),0.63);
        controller.close();
        QVERIFY(Backend::refreshVisualPack(game,temp.path(),0,{}));
        QCOMPARE(active(),original);
        QVERIFY(cursor.exists() && QFile::exists(cursorTexture));
        QVERIFY(Visuals::setCrosshair(pack,false));
        QVERIFY(!cursor.exists() && !QFile::exists(cursorTexture));
        QVERIFY(QFile::exists(pack+"ui/chat_screen.json"));
        QVERIFY(!controller.exists());
        QVERIFY(player.open(QIODevice::ReadOnly));
        QVERIFY(!player.readAll().contains("celestial_guard"));
        player.close();
        QVERIFY(!QFile::exists(pack+"textures/misc/enchanted_actor_glint.png"));
        QVERIFY(!QFile::exists(pack+"textures/blocks/fire_0.png"));
        QVERIFY(!QFile::exists(pack+"animations/celestial_guard.animation.json"));
        QCOMPARE(active().size(),2);
        QImage off(base+"development_resource_packs/CelestialCapes/textures/entity/celestial_live.png");
        QCOMPARE(off.pixelColor(40,40).alpha(),0);
        QCOMPARE(off.pixelColor(1023,511),QColor(Qt::blue));
        QCOMPARE(active().last().toObject()["pack_id"].toString(),"other");
        const auto channel=temp.filePath("glint.rgba");
        QVERIFY(!Visuals::prepareGlint(game,base,2,channel)); // Unknown pack keeps its defaults.
        auto own=active();
        own.removeLast();
        QVERIFY(global.open(QIODevice::WriteOnly));
        global.write(QJsonDocument(own).toJson());
        global.close();
        for(bool low:{true,false}){
            if(!low && game==temp.path())continue;
            const auto path=temp.filePath("fire.rgba");
            QVERIFY(Visuals::prepareFire(game,base,low,path));
            QFile flames(path);
            QVERIFY(flames.open(QIODevice::ReadOnly));
            const auto bytes=flames.readAll();
            QCOMPARE(bytes.size(),1+FIRE_BYTES);
            QCOMPARE(bytes.front(),char(low));
            for(int i=0;i<FIRE_COUNT;++i)
                QCOMPARE(bytes.mid(1+fireOffset(i+1)-16,16),QByteArray((const char *)fireMark[i],16));
        }
        for(int color:{1,2,3,4,5,0}){
            if(!color && game==temp.path())continue;
            QVERIFY(Visuals::prepareGlint(game,base,color,channel));
            QFile output(channel);
            QVERIFY(output.open(QIODevice::ReadOnly));
            QCOMPARE(output.size(),1+2*GLINT_BYTES);
            QCOMPARE(output.read(1),QByteArray(1,char(color)));
            int i=0;
            for(const auto &name:{"actor","item"}){
                QImage png(pack+"textures/misc/enchanted_"+name+"_glint.png");
                auto pixels=png.convertToFormat(QImage::Format_RGBA8888);
                auto raw=output.read(GLINT_BYTES);
                QCOMPARE(raw,QByteArray((const char *)pixels.constBits(),pixels.sizeInBytes()));
                QCOMPARE(raw.right(16),QByteArray((const char *)glintMark[i++],16));
            }
        }
    }
    void chatBadges() {
        QTemporaryDir tmp;
        QVERIFY(QDir(tmp.path()).mkpath("texts"));
        QFile lang(tmp.filePath("texts/en_US.lang"));
        QVERIFY(lang.open(QIODevice::WriteOnly));
        lang.write("chat.type.text=%s: %s\n");
        lang.close();
        QVERIFY(Backend::writeChatUi(tmp.path(),"TechnoLion44, Player Two"));
        QVERIFY(!lang.exists());
        for (auto name : {"hud_screen.json","chat_screen.json"}) {
            QFile file(tmp.filePath(QString("ui/")+name));
            QVERIFY(file.open(QIODevice::ReadOnly));
            auto raw=file.readAll();
            auto obj=QJsonDocument::fromJson(raw).object();
            QVERIFY(raw.contains("[CELESTIAL]"));
            QVERIFY(raw.contains("\"resolve_sibling_scope\": true"));
            QVERIFY(raw.contains("celestial_glow"));
            QCOMPARE(obj.value("celestial_light").toObject().value("anim_type").toString(),"alpha");
            QVERIFY(raw.contains("%.14s") && raw.contains("TechnoLion44> "));
            QVERIFY(raw.contains("%.14s") && raw.contains("TechnoLion44: "));
            QVERIFY(raw.contains("Player Two> "));
            QVERIFY(raw.contains("(#text - '<')"));
            QVERIFY(obj.contains("celestial_light") && obj.contains("celestial_dark"));
        }
        QVERIFY(Backend::writeChatUi(tmp.path(),""));
        QVERIFY(!lang.exists());
        QVERIFY(!QFile::exists(tmp.filePath("ui/hud_screen.json")));
        QVERIFY(!QFile::exists(tmp.filePath("ui/chat_screen.json")));
    }
    void rollingWindow() {
        Counter c;
        QCOMPARE(c.sample(0,true),1);
        QCOMPARE(c.sample(50,true),2);
        QCOMPARE(c.sample(999,false),2);
        QCOMPARE(c.sample(1000,false),1);
        QCOMPARE(c.sample(1050,false),0);
    }
    void soundtrackMetadata() {
        Backend backend;
        auto tracks=backend.trackCatalog();
        QCOMPARE(tracks.size(),103);
        for(const auto &entry:tracks) {
            auto info=entry.toMap();
            QVERIFY(!info["title"].toString().isEmpty());
            QVERIFY(!info["artist"].toString().isEmpty());
            QVERIFY(!QImage(":"+info["cover"].toUrl().path()).isNull());
        }
        QCOMPARE(tracks["calm3"].toMap()["title"].toString(),QString("Sweden"));
        QCOMPARE(tracks["pigstep_master"].toMap()["artist"].toString(),QString("Lena Raine"));
    }
    void inventoryAndChat() {
        WorldPanel panel;
        QVERIFY(!panel.update(false,false,false,0));
        QVERIFY(!panel.update(true,true,true,100));
        QVERIFY(panel.update(true,false,false,190));
        QVERIFY(panel.update(false,false,false,60000));
        QVERIFY(!panel.update(false,true,false,60500));
        QVERIFY(!panel.update(true,false,false,61000));
        QVERIFY(panel.update(true,false,true,62000));
    }
    void gameplayVisibility() {
        GameplayGate gate;
        QVERIFY(!gate.update(true,false,0));
        QVERIFY(!gate.update(true,true,100));
        QVERIFY(!gate.update(true,false,200));
        QVERIFY(!gate.update(true,true,400));
        QVERIFY(gate.update(true,true,750));
        QVERIFY(!gate.update(true,false,760));
        QVERIFY(!gate.update(true,true,800));
        QVERIFY(!gate.update(false,true,1300));
        QVERIFY(!gate.update(true,true,1500));
        QVERIFY(gate.update(true,true,1900));
    }
    void launcher() {
        QQuickStyle::setStyle("Material");
        QCoreApplication::setOrganizationName("CelestialTest");
        QStandardPaths::setTestModeEnabled(true);
        Backend backend;
        QVERIFY(backend.installEclipse().isEmpty());
        QQmlApplicationEngine engine;
        engine.rootContext()->setContextProperty("backend",&backend);
        QSignalSpy warnings(&engine,&QQmlEngine::warnings);
        engine.load(QUrl("qrc:/Main.qml"));
        QVERIFY(!engine.rootObjects().empty());
        auto window=qobject_cast<QQuickWindow*>(engine.rootObjects().first());
        QVERIFY(window);
        QVERIFY(QTest::qWaitForWindowActive(window));
        QVERIFY(!window->property("held").isValid());
        auto dialog=window->findChild<QQuickItem *>("visualDialog");
        QVERIFY(dialog && !dialog->isVisible());
        QTest::mouseClick(window,Qt::LeftButton,Qt::NoModifier,QPoint(260,39));
        QTRY_VERIFY(dialog->isVisible());
        QTest::keyClick(window,Qt::Key_Escape);
        QTRY_VERIFY(!dialog->isVisible());
        auto tab=window->findChild<QQuickItem *>("textureTab");
        auto view=window->findChild<QQuickItem *>("textureView");
        QVERIFY(tab && view && !view->isVisible());
        auto tabPoint=tab->mapToScene(tab->boundingRect().center()).toPoint();
        QTest::mouseClick(window,Qt::LeftButton,Qt::NoModifier,tabPoint);
        QVERIFY(view->isVisible());
        auto preview=window->findChild<QObject *>("packPreview");
        QVERIFY(preview);
        const auto before=backend.texturePacks();
        QTest::qWait(100);
        QTest::mouseClick(window,Qt::LeftButton,Qt::NoModifier,view->mapToScene(QPointF(258,70)).toPoint());
        QTRY_VERIFY(preview->property("visible").toBool());
        QTest::keyClick(window,Qt::Key_Escape);
        QTRY_VERIFY(!preview->property("visible").toBool());
        QCOMPARE(backend.texturePacks(),before);
        QTest::mouseClick(window,Qt::LeftButton,Qt::NoModifier,tabPoint-QPoint(214,0));
        QVERIFY(!view->isVisible());
        auto overlay = window->findChild<QQuickWindow *>("gameOverlay");
        QVERIFY(overlay);
        QVERIFY(!overlay->isVisible());
        QTest::keyClick(window,Qt::Key_W);
        QVERIFY(!overlay->isVisible());
        auto menu = window->findChild<QQuickWindow *>("celestialMenu");
        QVERIFY(menu);
        emit backend.menuRequested();
        QVERIFY(!menu->isVisible());
        backend.setProperty("active", true);
        emit backend.menuRequested();
        QTRY_VERIFY(menu->isVisible());
        QVERIFY(!overlay->isVisible());
        QTest::qWait(70);
        const QPoint center(menu->width()/2,menu->height()/2);
        const auto menuCenter=center-QPoint(0,33); // Theme picker sits below the home and module panels.
        auto click = [&](QPoint pos){ QTest::mouseClick(menu,Qt::LeftButton,Qt::NoModifier,pos); };
        // Ignore the opening key release, then close on the next complete press.
        QTest::keyRelease(menu,Qt::Key_K);
        QVERIFY(menu->isVisible());
        QTest::keyPress(menu,Qt::Key_K);
        QVERIFY(menu->isVisible());
        QTest::keyRelease(menu,Qt::Key_K);
        QVERIFY(!menu->isVisible());
        emit backend.menuRequested();
        QTRY_VERIFY(menu->isExposed());
        emit backend.menuRequested();
        QVERIFY(!menu->isVisible());
        emit backend.menuRequested();
        QTRY_VERIFY(menu->isExposed());
        click(center+QPoint(-247,0));
        QCOMPARE(menu->property("page").toInt(),4);
        auto music=menu->findChild<QObject *>("musicPage");
        QVERIFY(music);
        auto evalMusic=[&](QString code){
            QQmlExpression expression(qmlContext(music),music,code);
            auto result=expression.evaluate();
            if(expression.hasError())qWarning()<<expression.error();
            return result;
        };
        evalMusic("selectPlaylist(0);save([])");
        music->setProperty("library",QVariantMap{{"game/pigstep.ogg",QUrl("file:///pigstep.ogg")},
                                                {"game/clark.ogg",QUrl("file:///clark.ogg")}});
        auto search=menu->findChild<QQuickItem *>("musicSearch");
        QVERIFY(search);
        search->forceActiveFocus();
        QTest::keyClick(menu,Qt::Key_K);
        QCOMPARE(search->property("text").toString(),QString("k"));
        QVERIFY(menu->isVisible());
        QCOMPARE(evalMusic("results.length").toInt(),1);
        evalMusic("add('game/clark.ogg'); add('game/pigstep.ogg'); move(1,0)");
        QCOMPARE(evalMusic("queue.join(',')").toString(),QString("game/pigstep.ogg,game/clark.ogg"));
        QCOMPARE(evalMusic("JSON.parse(settings.playlist)[0]").toString(),QString("game/pigstep.ogg"));
        evalMusic("selectPlaylist(1);save([]);beginRename()");
        auto rename=menu->findChild<QQuickItem *>("playlistName");
        QVERIFY(rename && rename->hasActiveFocus());
        QTest::keyClick(menu,Qt::Key_K);
        QCOMPARE(rename->property("text").toString(),QString("k"));
        QVERIFY(menu->isVisible());
        rename->setProperty("text","  Night mix  ");
        QTest::keyClick(menu,Qt::Key_Return);
        QCOMPARE(evalMusic("JSON.parse(settings.playlistNames)[1]").toString(),QString("Night mix"));
        evalMusic("add('game/clark.ogg');selectPlaylist(2);save([]);selectPlaylist(3)");
        QCOMPARE(evalMusic("slot").toInt(),2);
        QCOMPARE(evalMusic("queue.length").toInt(),0);
        evalMusic("selectPlaylist(1)");
        QCOMPARE(evalMusic("queue.join(',')").toString(),QString("game/clark.ogg"));
        evalMusic("save([]);selectPlaylist(0)");
        QCOMPARE(evalMusic("queue.join(',')").toString(),QString("game/pigstep.ogg,game/clark.ogg"));
        evalMusic("remove(0); remove(0)");
        QCOMPARE(evalMusic("queue.length").toInt(),0);
        evalMusic("settings.musicLoop=false");
        auto loop=menu->findChild<QQuickItem *>("musicLoopButton");
        QVERIFY(loop);
        const auto loopPoint=loop->mapToScene(loop->boundingRect().center()).toPoint();
        click(loopPoint);
        QVERIFY(evalMusic("settings.musicLoop").toBool());
        evalMusic("settings.musicVolume=0.5");
        QTest::keyClick(menu,Qt::Key_Up);
        QCOMPARE(evalMusic("settings.musicVolume").toDouble(),0.55);
        QTest::keyClick(menu,Qt::Key_Down);
        QCOMPARE(evalMusic("settings.musicVolume").toDouble(),0.5);
        QCOMPARE(evalMusic("timestamp(65000)").toString(),QString("1:05"));
        if(qEnvironmentVariableIsSet("CELESTIAL_LONG_AUDIO_TEST")){
            auto audio=QUrl::fromLocalFile(qEnvironmentVariable("CELESTIAL_LONG_AUDIO_TEST"));
            QTemporaryDir imported;
            const auto artist=QDir(imported.path()).dirName().replace('_',' ');
            const auto filename=artist+" - Night Sky.ogg";
            const auto local=imported.filePath(filename);
            QVERIFY(QFile::copy(audio.toLocalFile(),local));
            music->setProperty("library",QVariantMap{{"input",QUrl::fromLocalFile(local)}});
            evalMusic("selectPlaylist(1); importFiles([library.input,library.input])");
            QCOMPARE(evalMusic("queue.length").toInt(),1);
            QCOMPARE(evalMusic("queue[0]").toString(),"@local/"+filename);
            QCOMPARE(evalMusic("title(queue[0])").toString(),QString("Night Sky"));
            QCOMPARE(evalMusic("info(queue[0]).artist").toString(),artist);
            QVERIFY(QFile::remove(local));
            const auto path=backend.importedTracks().value("@local/"+filename).toUrl().toLocalFile();
            auto removeSong=qScopeGuard([&]{QFile::remove(path);});
            QVERIFY(QFileInfo::exists(path));
            QCOMPARE(evalMusic("info(queue[0]).cover").toString(),QString("qrc:/celestial.svg"));
            const auto art=QFileInfo(path).dir().filePath(QFileInfo(path).completeBaseName()+".jpg");
            QVERIFY(QFile::copy(":/covers/alpha.jpg",art));
            auto removeArt=qScopeGuard([&]{QFile::remove(art);});
            evalMusic("reloadLibrary();loadQueue();play(0)");
            QTRY_VERIFY(music->property("playing").toBool());
            QCOMPARE(evalMusic("track.title").toString(),QString("Night Sky"));
            QCOMPARE(evalMusic("track.cover").toUrl(),QUrl::fromLocalFile(art));
            if(qEnvironmentVariableIsSet("CELESTIAL_MUSIC_SHOT")){
                QTest::qWait(100);
                menu->grabWindow().save(qEnvironmentVariable("CELESTIAL_MUSIC_SHOT"));
            }
            evalMusic("selectPlaylist(2)");
            QCOMPARE(music->property("current").toInt(),-1);
            evalMusic("selectPlaylist(1);save([]);selectPlaylist(0)");
            music->setProperty("library",QVariantMap{{"calm3.ogg",audio},{"pigstep_master.ogg",audio}});
            evalMusic("add('calm3.ogg');add('pigstep_master.ogg');play(1)");
            auto player=music->findChild<QObject *>("musicPlayer");
            QVERIFY(player);
            QTRY_VERIFY(player->property("duration").toLongLong()>10000);
            QVERIFY(QMetaObject::invokeMethod(player,"pause"));
            QVERIFY(player->setProperty("position",10000));
            QTRY_VERIFY(music->property("progress").toDouble()>0);
            QTest::keyClick(menu,Qt::Key_Left);
            QCOMPARE(music->property("current").toInt(),1);
            QTRY_COMPARE(player->property("position").toLongLong(),0);
            QCOMPARE(music->property("progress").toDouble(),0.);
            QVERIFY(player->setProperty("position",9999));
            QTest::keyClick(menu,Qt::Key_Left);
            QCOMPARE(music->property("current").toInt(),0);
            evalMusic("stop();save([])");
        }
        if(qEnvironmentVariableIsSet("CELESTIAL_AUDIO_TEST")){
            auto audio=QUrl::fromLocalFile(qEnvironmentVariable("CELESTIAL_AUDIO_TEST"));
            music->setProperty("library",QVariantMap{{"calm3.ogg",audio},{"pigstep_master.ogg",audio}});
            QQuickItem *card=nullptr;
            QList<QQuickItem *> pending{overlay->contentItem()};
            while(!pending.isEmpty()){
                auto item=pending.takeLast();
                if(item->objectName()=="module5"){card=item;break;}
                pending.append(item->childItems());
            }
            QVERIFY(card);
            evalMusic("settings.modules |= 32; add('calm3.ogg');add('pigstep_master.ogg');play(0)");
            QTRY_COMPARE(evalMusic("track?.title").toString(),QString("Sweden"));
            QTRY_VERIFY(music->property("playing").toBool());
            search->forceActiveFocus();
            QTest::keyClick(menu,Qt::Key_Right);
            QCOMPARE(music->property("current").toInt(),0);
            QTest::keyClick(menu,Qt::Key_Escape);
            QTest::keyClick(menu,Qt::Key_Left);
            QCOMPARE(music->property("current").toInt(),1);
            QTest::keyClick(menu,Qt::Key_Right);
            QCOMPARE(music->property("current").toInt(),0);
            QTest::keyClick(menu,Qt::Key_K);
            QVERIFY(!menu->isVisible());
            evalMusic("settings.musicVolume=0.98");
            emit backend.volumeRequested(1);
            QCOMPARE(evalMusic("settings.musicVolume").toDouble(),1.0);
            evalMusic("settings.musicVolume=0.02");
            emit backend.volumeRequested(-1);
            QCOMPARE(evalMusic("settings.musicVolume").toDouble(),0.0);
            evalMusic("settings.musicVolume=0.5");
            emit backend.trackRequested(1);
            QCOMPARE(music->property("current").toInt(),1);
            emit backend.trackRequested(-1);
            QCOMPARE(music->property("current").toInt(),0);
            QTRY_VERIFY(card->isVisible());
            QCOMPARE(card->x()+card->width(),overlay->width()-24);
            QCOMPARE(card->y()+card->height(),overlay->height()-24);
            auto player=music->findChild<QObject *>("musicPlayer");
            QVERIFY(player);
            QVERIFY(QMetaObject::invokeMethod(player,"pause"));
            QTRY_VERIFY(!card->isVisible());
            QVERIFY(QMetaObject::invokeMethod(player,"play"));
            QTRY_VERIFY(card->isVisible());
            QTRY_COMPARE(music->property("current").toInt(),1);
            QTRY_COMPARE(evalMusic("track?.artist").toString(),QString("Lena Raine"));
            QTRY_COMPARE(music->property("current").toInt(),0);
            evalMusic("settings.musicLoop=false");
            QTRY_COMPARE(music->property("current").toInt(),1);
            QTRY_COMPARE(music->property("current").toInt(),-1);
            QVERIFY(!card->isVisible());
            emit backend.menuRequested();
            QTRY_VERIFY(menu->isExposed());
            evalMusic("save([])");
        } else {
            click(loopPoint);
            QVERIFY(!evalMusic("settings.musicLoop").toBool());
            QTest::keyClick(menu,Qt::Key_Escape);
        }
        QCOMPARE(menu->property("page").toInt(),0);
        auto settings=menu->property("settings").value<QObject *>();
        auto picker=menu->findChild<QQuickItem *>("themePicker");
        QVERIFY(settings && picker && picker->isVisible());
        auto editor=menu->findChild<QQuickItem *>("editor");
        QVERIFY(editor);
        auto chooseTheme=[&](int index){
            click(picker->mapToScene(QPointF(140+36*index,28)).toPoint());
        };
        // Sample the clear space between the navigation glyph and its label.
        auto background = [&](int offset,int x=-105) {
            const QImage image = menu->grabWindow();
            return image.pixelColor((menuCenter+QPoint(x,offset))*image.devicePixelRatio()).name();
        };
        const auto themes=backend.menuThemes();
        QCOMPARE(themes.size(),6);
        const auto glyphs=backend.glyphs();
        for(const auto &name:window->property("names").value<QJSValue>().toVariant().toStringList())
            QVERIFY2(!glyphs.value(name).toList().isEmpty(),qPrintable(name));
        for(int i=0;i<themes.size();++i){
            chooseTheme(i);
            auto colors=themes.at(i).toMap();
            QCOMPARE(settings->property("menuTheme"),colors["name"]);
            QCOMPARE(editor->property("colors").toMap()["accent"],colors["accent"]);
            QTRY_COMPARE(background(-37),colors["button"].toString());
            QTest::mouseMove(menu,menuCenter+QPoint(0,-37));
            QTRY_COMPARE(background(-37),colors["hover"].toString());
            QTest::mouseMove(menu,center+QPoint(300,0));
        }
        chooseTheme(1);
        if(qEnvironmentVariableIsSet("CELESTIAL_THEME_SHOT")){
            QTest::qWait(100);
            menu->grabWindow().save(qEnvironmentVariable("CELESTIAL_THEME_SHOT"));
        }
        chooseTheme(0);
        for (int offset : {-37,21,79}) {
            QTest::mouseMove(menu,center+QPoint(-200,0));
            QTRY_COMPARE(background(offset),QString("#141820"));
            QTest::mouseMove(menu,menuCenter+QPoint(0,offset));
            QTRY_COMPARE(background(offset),QString("#245eb0"));
        }
        click(menuCenter+QPoint(0,79));
        QCOMPARE(menu->property("page").toInt(),3);
        auto prefs=menu->property("settings").value<QObject *>();
        click(center+QPoint(-148,-112));
        QCOMPARE(prefs->property("cape").toInt(),1);
        if (qEnvironmentVariableIsSet("CELESTIAL_CAPE_TEST_DIR"))
            QFile::copy(Backend::capeFile(),qEnvironmentVariable("CELESTIAL_CAPE_TEST_DIR")+"/logo.rgba");
        click(center+QPoint(0,-112));
        QCOMPARE(prefs->property("cape").toInt(),2);
        {
            click(center+QPoint(148,-112));
            QCOMPARE(prefs->property("cape").toInt(),3);
            QFile file(Backend::capeFile());
            QVERIFY(file.open(QIODevice::ReadOnly));
            QCOMPARE(file.size(),1+1024*512*4+157*(1+160*256*4));
            file.seek(1+1024*512*4);
            int duration=0;
            for(int i=0;i<157;i++) {
                char delay;
                QVERIFY(file.getChar(&delay));
                QVERIFY(delay==30 || delay==40);
                duration+=delay;
                QVERIFY(file.seek(file.pos()+160*256*4));
            }
            QCOMPARE(duration,5230);
        }
        click(center+QPoint(-148,72));
        QCOMPARE(prefs->property("cape").toInt(),4);
        const int atlasSize=1+1024*512*4;
        QCOMPARE(QFile(Backend::capeFile()).size(),atlasSize);
        if (qEnvironmentVariableIsSet("CELESTIAL_CAPE_TEST_DIR"))
            QFile::copy(Backend::capeFile(),qEnvironmentVariable("CELESTIAL_CAPE_TEST_DIR")+"/solar.rgba");
        click(center+QPoint(0,72));
        QCOMPARE(prefs->property("cape").toInt(),5);
        {
            QFile file(Backend::capeFile());
            QVERIFY(file.open(QIODevice::ReadOnly));
            const int frameSize=160*256*4;
            QCOMPARE(file.size(),atlasSize+42*(1+frameSize));
            QVERIFY(file.seek(atlasSize));
            QByteArray first;
            bool animated=false;
            for (int i=0;i<42;++i) {
                char delay;
                QVERIFY(file.getChar(&delay));
                QCOMPARE(int(delay),100);
                const auto frame=file.read(frameSize);
                if (i==0) first=frame;
                else if (first!=frame) animated=true;
            }
            QVERIFY(animated);
        }
        if (qEnvironmentVariableIsSet("CELESTIAL_CAPE_TEST_DIR"))
            QFile::copy(Backend::capeFile(),qEnvironmentVariable("CELESTIAL_CAPE_TEST_DIR")+"/pop-cat.rgba");
        click(center+QPoint(148,72));
        QCOMPARE(prefs->property("cape").toInt(),6);
        QCOMPARE(QFile(Backend::capeFile()).size(),atlasSize);
        const QImage portrait(":/button.png");
        QCOMPARE(portrait.size(),QSize(160,256));
        QFile buttonFile(Backend::capeFile());
        QVERIFY(buttonFile.open(QIODevice::ReadOnly));
        QCOMPARE(buttonFile.read(1),QByteArray(1,char(6)));
        QImage atlas(1024,512,QImage::Format_RGBA8888);
        QCOMPARE(buttonFile.read(reinterpret_cast<char *>(atlas.bits()),atlas.sizeInBytes()),atlas.sizeInBytes());
        for(int x:{16,192})
            QCOMPARE(atlas.copy(x,16,160,256),portrait.convertToFormat(QImage::Format_RGBA8888));
        if (qEnvironmentVariableIsSet("CELESTIAL_CAPE_TEST_DIR"))
            QFile::copy(Backend::capeFile(),qEnvironmentVariable("CELESTIAL_CAPE_TEST_DIR")+"/button.rgba");
        QTest::qWait(60);
        if (qEnvironmentVariableIsSet("CELESTIAL_CAPE_SHOT"))
            menu->grabWindow().save(qEnvironmentVariable("CELESTIAL_CAPE_SHOT"));
        click(center+QPoint(-90,236));
        QCOMPARE(prefs->property("cape").toInt(),0);
        click(center+QPoint(90,236));
        QCOMPARE(menu->property("page").toInt(),0);
        click(menuCenter-QPoint(0,37));
        QTest::qWait(40);
        QCOMPARE(menu->property("page").toInt(),1);
        QVERIFY(picker->isVisible());
        chooseTheme(2);
        QCOMPARE(settings->property("menuTheme").toString(),QString("Aurora"));
        QTRY_COMPARE(background(-116,-60),QString("#123e35"));
        settings->setProperty("modules",31);
        settings->setProperty("positions",QString("{}"));
        settings->setProperty("effects",QString("{}"));
        int original = settings->property("modules").toInt();
        QTest::mouseMove(menu,center+QPoint(300,0));
        QTest::qWait(60);
        if (qEnvironmentVariableIsSet("CELESTIAL_TEST_SHOT"))
            menu->grabWindow().save(qEnvironmentVariable("CELESTIAL_TEST_SHOT"));
        click(menuCenter+QPoint(186,148)); // Next
        QTest::qWait(40);
        settings->setProperty("crosshairStyle",0);
        QCOMPARE(backend.crosshairs().size(),6);
        for(int style=1;style<=6;++style){
            click(menuCenter+QPoint(155,-102));
            QCOMPARE(settings->property("crosshairStyle").toInt(),style%6);
            QCOMPARE(settings->property("modules").toInt(),original);
        }
        if(qEnvironmentVariableIsSet("CELESTIAL_STYLE_SHOT")){
            QTest::qWait(60);
            menu->grabWindow().save(qEnvironmentVariable("CELESTIAL_STYLE_SHOT"));
        }
        for (int row=0;row<6;row++) {
            click(menuCenter+QPoint(90,-102+42*row));
            QCOMPARE(settings->property("modules").toInt(),original | (((1<<(row+1))-1)<<6));
        }
        click(menuCenter+QPoint(186,148)); // Previous
        QTest::qWait(40);
        settings->setProperty("modules",original);
        click(menuCenter+QPoint(-92,148));
        QCOMPARE(menu->property("page").toInt(),6);
        click(center+QPoint(-100,78));
        QCOMPARE(menu->property("page").toInt(),1);
        click(menuCenter+QPoint(-92,148));
        click(center+QPoint(100,78));
        QCOMPARE(menu->property("page").toInt(),7);
        auto title=menu->findChild<QObject *>("hackTitle");
        QVERIFY(title);
        QCOMPARE(title->property("text").toString(),QString("Bro Really Thought"));
        QCOMPARE(settings->property("modules").toInt(),original);
        auto faces=menu->findChild<QQuickItem *>("prankFaces");
        QVERIFY(faces);
        QCOMPARE(faces->property("text").toString(),QString("🤣  🤣  🤣"));
        QTRY_VERIFY(faces->y()<80);
        QTest::qWait(10000);
        QTRY_VERIFY(faces->y()>84);
        QTRY_VERIFY(faces->y()<76);
        click(center+QPoint(0,78));
        QTRY_VERIFY(!menu->isVisible());
        auto line=overlay->findChild<QQuickItem *>("prankLine");
        QVERIFY(line);
        QCOMPARE(line->x(),0.0);
        QCOMPARE(line->y(),0.0);
        QCOMPARE(line->width(),qMin(overlay->width(),qMax(268,qCeil(overlay->width()*0.4))));
        QVERIFY(!line->property("server").toBool());
        QVERIFY(line->height()<overlay->height()/2);
        QTest::qWait(1800);
        QCOMPARE(line->property("shown").toInt(),0);
        QTRY_VERIFY(!line->isVisible());
        QVERIFY(QMetaObject::invokeMethod(line,"start",Q_ARG(QVariant,QVariant(true))));
        QVERIFY(line->height()>=overlay->height()/2);
        QCOMPARE(line->property("color").value<QColor>(),QColor(0,0,0,179));
        auto column=line->childItems().first();
        auto first=column->childItems().first();
        QCOMPARE(first->property("text").toString(),QString("<lightwave076483> I tried to hack"));
        QCOMPARE(line->property("shown").toInt(),0);
        QTest::qWait(1250);
        QCOMPARE(line->property("shown").toInt(),0);
        QTRY_VERIFY_WITH_TIMEOUT(line->property("shown").toInt()>=1,600);
        QTRY_VERIFY(line->property("shown").toInt()>=19);
        bool foundTimmy=false;
        for(auto item:column->childItems())
            if(item->property("text").toString()=="<LittleTimmy36678> I wike twurles")foundTimmy=true;
        QVERIFY(foundTimmy);
        QTRY_COMPARE(line->property("shown").toInt(),30);
        QVERIFY(column->height()<=line->height()-8);
        QVERIFY(line->property("firstRow").toInt()>0);
        QTRY_VERIFY(column->opacity()<1);
        QCOMPARE(line->opacity(),1.0);
        QTRY_VERIFY(column->opacity()==0);
        QTRY_VERIFY(!line->isVisible());
        const int classicPixels=line->property("pixels").toInt();
        QVERIFY(QMetaObject::invokeMethod(line,"start",Q_ARG(QVariant,QVariant(QString("mineville")))));
        QVERIFY(line->y()>overlay->height()/3);
        QCOMPARE(line->height(),qCeil(overlay->height()*0.30));
        QCOMPARE(line->property("color").value<QColor>().alpha(),0);
        QVERIFY(line->property("pixels").toInt()>classicPixels);
        auto ranks=line->property("ranks").value<QJSValue>().toVariant().toList();
        QCOMPARE(ranks.size(),6);
        QSet<int> unique;
        for(auto rank:ranks){
            QVERIFY(rank.toInt()>0 && rank.toInt()<=30);
            unique.insert(rank.toInt());
        }
        QCOMPARE(unique.size(),6);
        QTRY_VERIFY(column->y()>4);
        QTRY_COMPARE_WITH_TIMEOUT(line->property("shown").toInt(),30,8500);
        QTRY_VERIFY(column->opacity()==0);
        QMetaObject::invokeMethod(menu,"openMenu");
        QTRY_VERIFY(menu->isExposed());
        click(menuCenter-QPoint(0,37));
        QTest::qWait(40);
        click(menuCenter+QPoint(-129,122));
        QCOMPARE(menu->property("page").toInt(),5);
        click(center+QPoint(0,-124));
        QVERIFY(settings->property("effects").toString().contains("fire"));
        click(center+QPoint(0,-124));
        click(center+QPoint(100,-170));
        QTest::qWait(50);
        click(center+QPoint(0,-124));
        QVERIFY(settings->property("effects").toString().contains("damage"));
        if (qEnvironmentVariableIsSet("CELESTIAL_VISUAL_SHOT")) {
            QTest::qWait(100);
            menu->grabWindow().save(qEnvironmentVariable("CELESTIAL_VISUAL_SHOT"));
        }
        click(center+QPoint(0,-124));
        QCOMPARE(settings->property("effects").toString(),QString("{}"));
        QTest::keyClick(menu,Qt::Key_Escape);
        QCOMPARE(menu->property("page").toInt(),1);
        QCOMPARE(settings->property("menuTheme").toString(),QString("Aurora"));
        click(menuCenter+QPoint(-130,-32)); // Input category
        QTest::qWait(40);
        click(menuCenter+QPoint(90,-116));
        QCOMPARE(settings->property("modules").toInt(),original ^ 2);
        click(menuCenter+QPoint(90,-116));
        click(menuCenter+QPoint(230,-116));
        QCOMPARE(menu->property("page").toInt(),2);
        QCOMPARE(menu->findChild<QObject *>("editor")->property("selected").toInt(),1);
        QTest::keyClick(menu,Qt::Key_Escape);
        click(menuCenter-QPoint(0,37));
        QTest::qWait(40);
        click(menuCenter+QPoint(90,-116));
        QCOMPARE(settings->property("modules").toInt(),original ^ 1);
        QTest::keyClick(menu,Qt::Key_K);
        QTRY_VERIFY(overlay->isExposed());
        auto painted = [&](int x, int y) {
            const QImage image = overlay->grabWindow();
            if (image.isNull()) return false;
            return image.pixelColor(QPoint(x,y)*image.devicePixelRatio()).alpha() > 100;
        };
        QTRY_VERIFY(painted(100,110));
        auto keyColor=[&]{
            const auto image=overlay->grabWindow();
            return image.pixelColor(QPoint(92,110)*image.devicePixelRatio()).name();
        };
        backend.setProperty("keys",1);
        QTRY_COMPARE(keyColor(),QString("#43e0b5")); // Aurora W key
        backend.setProperty("keys",0);
        QTRY_VERIFY(keyColor()!=QString("#43e0b5"));
        QVERIFY(!painted(50,75));
        emit backend.menuRequested();
        QTRY_VERIFY(menu->isExposed());
        click(menuCenter-QPoint(0,37));
        QTest::qWait(40);
        click(menuCenter+QPoint(90,-116));
        QTest::keyClick(menu,Qt::Key_Escape);
        click(menuCenter+QPoint(0,21));
        QCOMPARE(menu->property("page").toInt(),2);
        if(qEnvironmentVariableIsSet("CELESTIAL_LAYOUT_SHOT")){
            QTest::qWait(100);
            menu->grabWindow().save(qEnvironmentVariable("CELESTIAL_LAYOUT_SHOT"));
        }
        settings->setProperty("positions",QString("{}"));
        QTest::mousePress(menu,Qt::LeftButton,Qt::NoModifier,QPoint(60,75));
        QTest::mouseMove(menu,QPoint(300,200));
        QTest::mouseRelease(menu,Qt::LeftButton,Qt::NoModifier,QPoint(300,200));
        auto layout = [&] {
            return QJsonDocument::fromJson(settings->property("positions").toByteArray()).object()["0"].toObject();
        };
        QVERIFY(layout()["x"].toDouble() > 0.2);
        click(QPoint(center.x()+23,menu->height()-47));
        QCOMPARE(layout()["zoom"].toDouble(),1.1);
        QTest::keyClick(menu,Qt::Key_K);
        QVERIFY(!menu->isVisible());
        QVERIFY(overlay->isVisible());
        QTRY_VERIFY(overlay->isExposed());
        QTRY_VERIFY(painted(300,200));
        QVERIFY(!painted(50,75));
        // The right edge extends beyond the original 172px tile at 110%.
        const int left = qRound(layout()["x"].toDouble()*(overlay->width()-172*1.1));
        QVERIFY(painted(left+182,200));
        QVERIFY(!painted(left+195,200));
        // Only the new widgets are enabled. They operate independently of the legacy tiles.
        settings->setProperty("modules",0xfc0);
        backend.setProperty("keys",128|256);
        backend.setProperty("left",7);
        backend.setProperty("fps",60);
        const QPoint middle(overlay->width()/2,overlay->height()/2);
        QTRY_VERIFY(painted(middle.x(),middle.y()-11));
        QVERIFY(!painted(middle.x(),middle.y()));
        QList<QImage> shapes;
        for(int style=0;style<6;++style){
            settings->setProperty("crosshairStyle",style);
            QTest::qWait(30);
            auto image=overlay->grabWindow();
            auto mark=image.copy(QRect(middle-QPoint(16,16),QSize(32,32)));
            QVERIFY(!shapes.contains(mark));
            shapes.append(mark);
        }
        settings->setProperty("crosshairStyle",0);
        QVERIFY(backend.memoryUsage()>=0 && backend.memoryUsage()<=100);
        auto pixel=[&](int x,int y){
            const auto image=overlay->grabWindow();
            return image.pixelColor(QPoint(x,y)*image.devicePixelRatio()).name();
        };
        QCOMPARE(pixel(36,330),QString("#43e0b5"));
        QCOMPARE(pixel(118,330),QString("#43e0b5"));
        // The second newest sample is drawn in the theme accent after two 250 ms ticks.
        QTRY_COMPARE(pixel(overlay->width()-38,176),QString("#43e0b5"));
        QTRY_COMPARE(pixel(overlay->width()-38,243),QString("#43e0b5"));
        backend.setProperty("keys",0);
        backend.setProperty("left",0);
        backend.setProperty("fps",-1);
        settings->setProperty("modules",0);
        QTRY_VERIFY(!painted(middle.x(),middle.y()-11));
        auto mark=overlay->findChild<QQuickItem *>("celestialWatermark");
        QVERIFY(mark);
        QTRY_VERIFY(overlay->isVisible());
        QCOMPARE(mark->width(),36);
        QCOMPARE(mark->x()+mark->width(),overlay->width()-16);
        QTRY_VERIFY(painted(overlay->width()-26,30));
        backend.setProperty("gameFocused",true);
        backend.setProperty("active",false);
        backend.setProperty("worldPanel",true);
        QCOMPARE(mark->width(),36);
        QCOMPARE(mark->x()+mark->width(),overlay->width()-16);
        backend.setProperty("worldPanel",false);
        QCOMPARE(mark->width(),84);
        QCOMPARE(mark->x(),22);
        QTRY_VERIFY(painted(81,54));
        settings->setProperty("modules",31);
        QVERIFY(!painted(100,110));
        backend.setProperty("gameFocused",false);
        QTRY_VERIFY(!overlay->isVisible());
        backend.setProperty("active",true);
        emit backend.menuRequested();
        QCOMPARE(menu->property("page").toInt(),0);
        QCOMPARE(layout()["zoom"].toDouble(),1.1);
        emit backend.gameClosed();
        QVERIFY(!menu->isVisible());
        settings->setProperty("positions",QString("{}"));
        settings->setProperty("modules",31);
        QCOMPARE(warnings.count(),0);
    }
};
QTEST_MAIN(Tests)
#include "celestial_tests.moc"
