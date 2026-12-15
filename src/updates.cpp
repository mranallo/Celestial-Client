#include "backend.h"
#include <QCoreApplication>
#include <QFile>
#include <QProcess>
#include <QStandardPaths>

static QStringList arguments(const QString &mode){
    QFile script(":/linux_updates.py");
    if(!script.open(QIODevice::ReadOnly))return {};
    return {"-I","-c",QString::fromUtf8(script.readAll()),mode,QCoreApplication::applicationVersion()};
}

bool Backend::startCached(){
    if(QStandardPaths::isTestModeEnabled() || qEnvironmentVariableIsSet("OMARCHY_LOOK_SCREENSHOT")
       || QFile::exists(QCoreApplication::applicationDirPath()+"/CMakeCache.txt"))return false;
    QProcess check;
    check.start("python3",arguments("cached"));
    if(!check.waitForFinished(3000) || check.exitCode()!=0)return false;
    const auto exe=QString::fromUtf8(check.readAllStandardOutput()).trimmed();
    return !exe.isEmpty() && QProcess::startDetached(exe,QCoreApplication::arguments().mid(1));
}

void Backend::checkUpdates(const QString &feed){
    if(checking || QStandardPaths::isTestModeEnabled() || qEnvironmentVariableIsSet("OMARCHY_LOOK_SCREENSHOT"))return;
    if(feed.isEmpty()){emit updateChecked("Automatic checks off");return;}
    auto check=new QProcess(this);
    checking=true;
    connect(check,&QProcess::finished,this,[this,check](int code){
        const auto result=QString::fromUtf8(check->readAllStandardOutput()).trimmed();
        emit updateChecked(code || result.isEmpty()?QString("Update check failed"):result);
        checking=false;check->deleteLater();
    });
    connect(check,&QProcess::errorOccurred,this,[this,check](QProcess::ProcessError error){
        if(error==QProcess::FailedToStart){checking=false;emit updateChecked("Updater unavailable");check->deleteLater();}
    });
    QTimer::singleShot(60000,check,[check]{if(check->state()!=QProcess::NotRunning)check->kill();});
    check->start("python3",arguments("check")<<feed);
}
