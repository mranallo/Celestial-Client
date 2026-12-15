#include <QQuickItem>
#include <QQmlExpression>
#include <QtTest>
#include <QQmlApplicationEngine>
#include <QQmlContext>
#include <QQuickWindow>
#include <QQuickStyle>
#include "backend.h"

class Tests : public QObject {
    Q_OBJECT
private slots:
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
            const auto folder=base+"resource_packs/CelestialCapes/";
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
        QVERIFY(Backend::applyCape(game,temp.path(),0));
        QCOMPARE(active().size(),2);
        QImage off(base+"resource_packs/CelestialCapes/textures/entity/celestial_live.png");
        QCOMPARE(off.pixelColor(40,40).alpha(),0);
        QCOMPARE(off.pixelColor(1023,511),QColor(Qt::blue));
        QCOMPARE(active().last().toObject()["pack_id"].toString(),"other");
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
        auto background = [&](int offset) {
            const QImage image = menu->grabWindow();
            return image.pixelColor((center+QPoint(-120,offset))*image.devicePixelRatio()).name();
        };
        for (int offset : {-37,21,79}) {
            QTest::mouseMove(menu,center+QPoint(-200,0));
            QTRY_COMPARE(background(offset),QString("#141820"));
            QTest::mouseMove(menu,center+QPoint(0,offset));
            QTRY_COMPARE(background(offset),QString("#245eb0"));
        }
        click(center+QPoint(0,79));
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
        click(center-QPoint(0,37));
        QTest::qWait(40);
        QCOMPARE(menu->property("page").toInt(),1);
        QObject *settings = menu->property("settings").value<QObject *>();
        QVERIFY(settings);
        settings->setProperty("modules",31);
        settings->setProperty("positions",QString("{}"));
        int original = settings->property("modules").toInt();
        QTest::mouseMove(menu,center+QPoint(300,0));
        QTest::qWait(60);
        if (qEnvironmentVariableIsSet("CELESTIAL_TEST_SHOT"))
            menu->grabWindow().save(qEnvironmentVariable("CELESTIAL_TEST_SHOT"));
        click(center+QPoint(-130,-11)); // Input category
        QTest::qWait(40);
        click(center+QPoint(90,-95));
        QCOMPARE(settings->property("modules").toInt(),original ^ 2);
        click(center+QPoint(90,-95));
        click(center+QPoint(230,-95));
        QCOMPARE(menu->property("page").toInt(),2);
        QCOMPARE(menu->findChild<QObject *>("editor")->property("selected").toInt(),1);
        QTest::keyClick(menu,Qt::Key_Escape);
        click(center-QPoint(0,37));
        QTest::qWait(40);
        click(center+QPoint(90,-95));
        QCOMPARE(settings->property("modules").toInt(),original ^ 1);
        QTest::keyClick(menu,Qt::Key_K);
        QTRY_VERIFY(overlay->isExposed());
        auto painted = [&](int x, int y) {
            const QImage image = overlay->grabWindow();
            if (image.isNull()) return false;
            return image.pixelColor(QPoint(x,y)*image.devicePixelRatio()).alpha() > 100;
        };
        QTRY_VERIFY(painted(100,110));
        QVERIFY(!painted(50,75));
        emit backend.menuRequested();
        QTRY_VERIFY(menu->isExposed());
        click(center-QPoint(0,37));
        QTest::qWait(40);
        click(center+QPoint(90,-95));
        QTest::keyClick(menu,Qt::Key_Escape);
        click(center+QPoint(0,21));
        QCOMPARE(menu->property("page").toInt(),2);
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
        settings->setProperty("modules",0);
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
