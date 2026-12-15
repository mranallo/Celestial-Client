// Celestial Client desktop launcher

#include <QGuiApplication>
#include <QFile>
#include <QIcon>
#include <QLocalServer>
#include <QLocalSocket>
#include <QLockFile>
#include <QStandardPaths>
#include <QKeySequence>
#include <QQmlApplicationEngine>
#include <QQmlContext>
#include <QQuickStyle>
#include <QQuickWindow>
#include <QTimer>
#include <QUrl>

#include "backend.h"

int main(int argc, char *argv[]) {
    QGuiApplication app(argc, argv);
    app.setApplicationName("celestial");
    app.setOrganizationName("Celestial");
    QFile version(":/version");
    if(version.open(QIODevice::ReadOnly))app.setApplicationVersion(QString::fromUtf8(version.readAll()).trimmed());
    if(Backend::startCached())return 0;

    // Matches the window to celestial.desktop, so the compositor (Wayland app_id)
    // and the launcher pick up the installed icon. The compiled-in copy covers
    // a run from build/, and needs qt6-svg's icon engine.
    app.setDesktopFileName("celestial");
    app.setWindowIcon(QIcon::fromTheme("celestial", QIcon(":/celestial.svg")));

    QQuickStyle::setStyle("Material");

    // A second overlay would keep drawing stale settings over the current HUD.
    const auto endpoint = QStandardPaths::writableLocation(QStandardPaths::RuntimeLocation)
        + "/celestial-launcher";
    QLockFile lock(endpoint + ".lock");
    QLocalServer server;
    if (!qEnvironmentVariableIsSet("OMARCHY_LOOK_SCREENSHOT")) {
        if (!lock.tryLock()) {
            QLocalSocket existing;
            existing.connectToServer(endpoint);
            if (existing.waitForConnected(1000)) return 0;
            qCritical() << "Could not reach the running Celestial launcher.";
            return 1;
        }
        QLocalServer::removeServer(endpoint);
        server.setSocketOptions(QLocalServer::UserAccessOption);
        if (!server.listen(endpoint)) {
            qCritical() << server.errorString();
            return 1;
        }
    }

    Backend backend;
    if (!qEnvironmentVariableIsSet("OMARCHY_LOOK_SCREENSHOT")) {
        const auto error=backend.installEclipse();
        if (!error.isEmpty()) qWarning() << error;
        const auto solarError=backend.installSolar();
        if (!solarError.isEmpty()) qWarning() << solarError;
        const auto buttonError=backend.installButton();
        if (!buttonError.isEmpty()) qWarning() << buttonError;
    }

    QQmlApplicationEngine engine;
    engine.rootContext()->setContextProperty("backend", &backend);
    engine.load(QUrl("qrc:/Main.qml"));
    if (engine.rootObjects().isEmpty())
        return 1;

    auto *launcher = qobject_cast<QQuickWindow *>(engine.rootObjects().first());
    QObject::connect(&server, &QLocalServer::newConnection, launcher, [&server,launcher] {
        while (auto *connection = server.nextPendingConnection()) connection->deleteLater();
        if (launcher->visibility() == QWindow::Minimized) launcher->showNormal();
        launcher->show();
        launcher->requestActivate();
    });

    // `omarchy agent look app` runs the app offscreen with these set, to see
    // the window without a display: size it to OMARCHY_LOOK_SIZE when given,
    // press the keys in OMARCHY_LOOK_KEYS through the window's Shortcuts,
    // save it once it has settled, and quit.
    if (const QString shot = qEnvironmentVariable("OMARCHY_LOOK_SCREENSHOT"); !shot.isEmpty()) {
        const QStringList size = qEnvironmentVariable("OMARCHY_LOOK_SIZE").split('x');
        if (auto *window = qobject_cast<QQuickWindow *>(engine.rootObjects().constFirst()); window && size.size() == 2)
            window->resize(size[0].toInt(), size[1].toInt());
        const QStringList keys = qEnvironmentVariable("OMARCHY_LOOK_KEYS").split(' ', Qt::SkipEmptyParts);
        for (int i = 0; i < keys.size(); ++i) {
            QTimer::singleShot(800 + i * 300, &app, [&engine, key = QKeySequence(keys[i])] {
                for (QObject *shortcut : engine.rootObjects().constFirst()->findChildren<QObject *>()) {
                    if (qstrcmp(shortcut->metaObject()->className(), "QQuickShortcut") == 0
                        && shortcut->property("enabled").toBool()
                        && QKeySequence(shortcut->property("sequence").toString()) == key) {
                        QMetaObject::invokeMethod(shortcut, "activated");
                        break;
                    }
                }
            });
        }
        const int delay = qEnvironmentVariableIsSet("OMARCHY_LOOK_DELAY_MS") ? qEnvironmentVariableIntValue("OMARCHY_LOOK_DELAY_MS") : 1500;
        QTimer::singleShot(800 + keys.size() * 300 + delay, &app, [&engine, shot] {
            if (auto *window = qobject_cast<QQuickWindow *>(engine.rootObjects().constFirst()))
                window->grabWindow().save(shot);
            QCoreApplication::quit();
        });
    }

    return app.exec();
}
