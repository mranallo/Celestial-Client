#include "backend.h"
#include <QCryptographicHash>
#include <QFile>
#include <QFileInfo>
#include <QImageReader>
#include <QStandardPaths>

namespace {
QDir musicDir(){
    return QDir(QStandardPaths::writableLocation(QStandardPaths::GenericDataLocation)+"/Celestial/Music");
}
const QStringList extensions={"ogg","mp3","wav","flac"};
QString trackId(const QString &fileName){return "@local/"+fileName;}

QByteArray digest(const QString &path){
    QFile f(path);
    QCryptographicHash hash(QCryptographicHash::Sha256);
    return f.open(QIODevice::ReadOnly) && hash.addData(&f)?hash.result():QByteArray{};
}
}

QVariantMap Backend::importedTracks() const {
    QVariantMap tracks;
    const auto dir=musicDir();
    for(const auto &file:dir.entryInfoList(QDir::Files|QDir::Readable|QDir::NoSymLinks)){
        if(extensions.contains(file.suffix().toLower()))
            tracks.insert(trackId(file.fileName()),QUrl::fromLocalFile(file.absoluteFilePath()));
    }
    return tracks;
}

QVariantMap Backend::importedCovers() const {
    QVariantMap covers;
    const auto files=musicDir().entryInfoList({"*.jpg","*.jpeg","*.png"},QDir::Files|QDir::Readable|QDir::NoSymLinks);
    for(const auto &file:files){
        QImageReader image(file.absoluteFilePath());
        if(image.canRead())
            covers.insert(trackId(file.completeBaseName()),QUrl::fromLocalFile(file.absoluteFilePath()));
    }
    return covers;
}

QStringList Backend::importMusic(const QList<QUrl> &urls) const {
    const auto dir=musicDir();
    if(!dir.mkpath("."))return {};
    QStringList ids;
    for(const auto &url:urls){
        const QFileInfo src(url.toLocalFile());
        if(!url.isLocalFile() || !src.isFile() || !src.isReadable() || src.size()==0 ||
           !extensions.contains(src.suffix().toLower()))continue;
        auto name=src.fileName();
        QByteArray original;
        for(int i=2;;++i){
            const QFileInfo dest(dir.filePath(name));
            if(!dest.exists() && !dest.isSymLink()){
                if(QFile::copy(src.filePath(),dest.filePath()))ids.append(trackId(name));
                break;
            }
            if(!dest.isSymLink() && dest.isFile() && dest.size()==src.size()){
                if(original.isEmpty())original=digest(src.filePath());
                if(!original.isEmpty() && original==digest(dest.filePath())){
                    ids.append(trackId(name));
                    break;
                }
            }
            name=src.completeBaseName()+" ("+QString::number(i)+")."+src.suffix();
        }
    }
    return ids;
}
