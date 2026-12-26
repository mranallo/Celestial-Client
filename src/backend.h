#pragma once
#include <QObject>
#include <QJsonObject>
#include <QDir>
#include <QUrl>
#include <QWindow>
#include <QQueue>
#include <QTimer>
#include <QElapsedTimer>

// Require a sustained hidden cursor so brief changes during startup stay invisible.
struct GameplayGate {
    qint64 hiddenSince = -1;
    bool update(bool focused, bool hidden, qint64 now) {
        if (!focused || !hidden) {
            hiddenSince = -1;
            return false;
        }
        if (hiddenSince < 0) hiddenSince = now;
        return now - hiddenSince >= 350;
    }
};

// A visible cursor after an inventory/chat shortcut is still part of gameplay.
struct WorldPanel {
    qint64 requestedUntil = -1;
    bool open = false;
    bool update(bool wasPlaying, bool playing, bool shortcut, qint64 now) {
        if (wasPlaying && shortcut) requestedUntil = now + 600;
        if (playing) open = false;
        else if (wasPlaying) open = now <= requestedUntil;
        if (!playing) requestedUntil = -1;
        return open;
    }
};

struct Counter {
    QQueue<qint64> times;
    int sample(qint64 now, bool pressed) {
        if (pressed) times.enqueue(now);
        while (!times.empty() && now-times.head() >= 1000) times.dequeue();
        return times.size();
    }
};

class Backend : public QObject {
    Q_OBJECT
    Q_PROPERTY(QString status MEMBER status NOTIFY changed)
    Q_PROPERTY(int keys MEMBER keys NOTIFY changed)
    Q_PROPERTY(int left MEMBER left NOTIFY changed)
    Q_PROPERTY(int right MEMBER right NOTIFY changed)
    Q_PROPERTY(int fps MEMBER fps NOTIFY changed)
    Q_PROPERTY(int peak MEMBER peak NOTIFY changed)
    Q_PROPERTY(int seconds MEMBER seconds NOTIFY changed)
    Q_PROPERTY(bool worldPanel MEMBER worldPanel NOTIFY changed)
    Q_PROPERTY(bool gameFocused MEMBER gameFocused NOTIFY changed)
    Q_PROPERTY(bool active MEMBER active NOTIFY changed)
    Q_PROPERTY(bool monitoring READ monitoring NOTIFY changed)
    Q_PROPERTY(QVariantMap glyphs READ glyphs CONSTANT)
    Q_PROPERTY(QVariantList crosshairs READ crosshairs CONSTANT)
    Q_PROPERTY(bool ready READ ready CONSTANT)
public:
    Backend();
    static bool startCached();
    Q_INVOKABLE void checkUpdates(const QString &feed);
    static QString gameDirectory(const QDir &versions);
    ~Backend();
    bool monitoring() const { return timer.isActive(); }
    bool ready() const { return !program.isEmpty(); }
    static bool latestServerJoin(const QDir &history,qint64 since,bool *lower=nullptr);
    Q_INVOKABLE QString serverSession() const;
    Q_INVOKABLE QString gameVersion() const;
    Q_INVOKABLE int memoryUsage() const;
    Q_INVOKABLE QVariantMap musicLibrary() const;
    Q_INVOKABLE QVariantMap folderTracks(const QUrl &folder) const;
    Q_INVOKABLE QVariantMap trackCatalog() const;
    Q_INVOKABLE QVariantMap importedTracks() const;
    Q_INVOKABLE QVariantMap importedCovers() const;
    Q_INVOKABLE QStringList importMusic(const QList<QUrl> &urls) const;
    Q_INVOKABLE QVariantList packPreview(const QString &id) const;
    Q_INVOKABLE QVariantList texturePacks() const;
    QString installEclipse();
    QString installSolar();
    QString installButton();
    Q_INVOKABLE QString importTexturePack(const QUrl &url);
    Q_INVOKABLE QString toggleTexturePack(const QString &id, bool enable);
    Q_INVOKABLE void openTextureFolder();
    Q_INVOKABLE void launch(int cape, const QString &names, const QString &effects, bool customCrosshair);
    QVariantMap glyphs() const;
    QVariantList crosshairs() const;
    Q_INVOKABLE bool setCustomCrosshair(bool enabled);
    Q_INVOKABLE QVariantList menuThemes() const;
    Q_INVOKABLE QVariantList visualModules() const;
    Q_INVOKABLE QString textureFeedback(const QString &id,int choice) const;
    Q_INVOKABLE QString updateVisual(const QString &id,const QString &effects,int cape);
    static bool refreshVisualPack(const QString &game,const QString &data,int design,const QJsonObject &effects);
    static bool applyOptions(const QString &base, const QJsonObject &effects);
    static bool writeChatUi(const QString &folder,const QString &names);
    Q_INVOKABLE QString capePreview(int design) const;
    static QString capeFile();
    Q_INVOKABLE bool selectCape(int design);
    static bool applyCape(const QString &game, const QString &data, int design, const QJsonObject &effects = {});
    Q_INVOKABLE void configure(QWindow *window, bool interactive);
    Q_INVOKABLE void monitor(bool on);
signals:
    void updateChecked(const QString &result);
    void changed();
    void menuRequested();
    void trackRequested(int direction);
    void volumeRequested(int direction);
    void gameClosed();
private:
    QString installBundledPack(const QString &name, const QString &id, const QJsonArray &version);
    struct Input;
    Input *input = nullptr;
    void sample();
    qint64 sessionStart=0;
    QString status, program;
    int keys=0,left=0,right=0,fps=-1,peak=0,seconds=0;
    bool active=false, gameFocused=false, worldPanel=false;
    bool checking=false;
    QString glintFile,fireFile;
    QTimer timer;
    QElapsedTimer elapsed;
    Counter l,r,frames;
};
