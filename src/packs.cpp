#include "backend.h"
#include <QDesktopServices>
#include <QJsonArray>
#include <QJsonDocument>
#include <QJsonObject>
#include <QSaveFile>
#include <QRegularExpression>
#include <QStandardPaths>
#include <QTemporaryDir>
#include <QUrl>
#include <QUuid>
#include <archive.h>
#include <archive_entry.h>
#include <memory>

namespace {
QString base() {
    return QStandardPaths::writableLocation(QStandardPaths::GenericDataLocation)
        + "/mcpelauncher/games/com.mojang/";
}
QString folder() { return base()+"resource_packs"; }
QString config() { return base()+"minecraftpe/global_resource_packs.json"; }
const QString buttonId="02638ae3-3a47-4a5a-81da-2bd168deac82";
const QString celestial="67a6557b-0563-4b3a-a418-b12c793bad41";

QJsonObject readPack(const QDir &dir) {
    QFile file(dir.filePath("manifest.json"));
    if(!file.open(QIODevice::ReadOnly) || file.size()>1024*1024)return {};
    const auto doc=QJsonDocument::fromJson(file.readAll()).object();
    auto header=doc["header"].toObject();
    const auto modules=doc["modules"].toArray();
    if(modules.isEmpty())return {};
    for(auto module:modules)
        if(module.toObject()["type"]!="resources")return {};
    QUuid id(header["uuid"].toString());
    if(id.isNull() || id==QUuid(celestial) || header["version"].toArray().size()!=3)return {};
    header["uuid"]=id.toString(QUuid::WithoutBraces);
    return header;
}
QString description(const QDir &dir,QString text) {
    text=text.trimmed();
    if(!text.isEmpty() && !text.contains(' ')){
        QFile lang(dir.filePath("texts/en_US.lang"));
        if(lang.open(QIODevice::ReadOnly) && lang.size()<=1024*1024){
            const auto prefix=text+"=";
            const auto lines=QString::fromUtf8(lang.readAll()).split('\n');
            for(const auto &line:lines){
                if(line.startsWith(prefix)){
                    text=line.mid(prefix.size()).section("##",0,0);
                    break;
                }
            }
        }
    }
    text.remove(QRegularExpression("§[a-zA-Z0-9]"));
    text=text.replace("\\n"," ").simplified();
    if(text.isEmpty() || text=="pack.description" || text=="pack_description")
        return "No description provided.";
    return text;
}
QJsonDocument activePacks() {
    QFile file(config());
    if(!file.exists())return QJsonDocument(QJsonArray());
    if(!file.open(QIODevice::ReadOnly))return {};
    return QJsonDocument::fromJson(file.readAll());
}
}

QVariantList Backend::texturePacks() const {
    QVariantList result, button, community;
    QSet<QUuid> active;
    for(auto item:activePacks().array())active.insert(QUuid(item.toObject()["pack_id"].toString()));
    for(const auto &entry:QDir(folder()).entryInfoList(QDir::Dirs|QDir::NoDotAndDotDot|QDir::NoSymLinks)){
        QDir dir(entry.absoluteFilePath());
        auto header=readPack(dir);
        if(header.isEmpty())continue;
        QString name=header["name"].toString();
        if(name.isEmpty() || name=="pack.name" || name=="pack_name")name=dir.dirName();
        QString id=header["uuid"].toString();
        const bool eclipse=id=="decfea67-63f4-4a99-bcbe-bba98b8fe715";
        const bool solar=id=="de125d9a-51d8-48a3-b742-80fc970b9790";
        auto &group=(eclipse || solar)?result:id==buttonId?button:community;
        group.insert(eclipse?0:group.size(),QVariantMap{{"name",name},{"id",id},{"version",header["version"].toArray().toVariantList()},
            {"description",description(dir,header["description"].toString())},
            {"enabled",active.contains(QUuid(id))},{"icon",dir.exists("pack_icon.png")?
                QUrl::fromLocalFile(dir.filePath("pack_icon.png")):QUrl("qrc:/celestial.svg")}});
    }
    return result+button+community;
}

QVariantList Backend::packPreview(const QString &id) const {
    QVariantList samples;
    for(const auto &entry:QDir(folder()).entryInfoList(QDir::Dirs|QDir::NoDotAndDotDot|QDir::NoSymLinks)){
        QDir dir(entry.absoluteFilePath());
        if(readPack(dir)["uuid"].toString()!=id || id.isEmpty())continue;
        QSet<QString> seen;
        auto add=[&](QString path){
            QFileInfo file(dir.filePath(path));
            if(samples.size()>=12 || seen.contains(path) || !file.isFile() || file.isSymLink()
               || file.size()>8388608 || !file.canonicalFilePath().startsWith(dir.absolutePath()+"/"))return;
            seen.insert(path);
            auto label=file.baseName().replace('_',' ');
            if(label=="cubemap 0")label="Sky";
            samples.append(QVariantMap{{"url",QUrl::fromLocalFile(file.absoluteFilePath())},{"label",label}});
        };
        const QString sky="textures/environment/overworld_cubemap/cubemap_0.png";
        add(sky);
        if(samples.isEmpty()){
            for(const auto &variant:QDir(dir.filePath("subpacks")).entryList(QDir::Dirs|QDir::NoDotAndDotDot|QDir::NoSymLinks)){
                add("subpacks/"+variant+"/"+sky);
                if(!samples.isEmpty())break;
            }
        }
        if(id==buttonId){
            for(const auto &key:{"totem","diamond_helmet","netherite_helmet","diamond_chestplate",
                                 "netherite_chestplate","diamond_sword","netherite_sword","diamond_axe",
                                 "bow_standby","mace","ender_pearl"})
                add("textures/items/"+QString(key)+".png");
        }
        for(const auto &key:{"items/diamond_sword","items/apple_golden","items/ender_pearl","items/bow_standby",
                             "items/diamond_chestplate","items/mace","items/totem","items/end_crystal",
                             "blocks/wool_colored_blue","blocks/tnt_side","blocks/obsidian","blocks/diamond_ore"})
            add("textures/"+QString(key)+".png");
        for(const auto &path:{"textures/items","textures/blocks","textures/ui","textures"}){
            if(samples.size()>=12)break;
            for(const auto &file:QDir(dir.filePath(path)).entryList({"*.png"},QDir::Files,QDir::Name)){
                add(QString(path)+"/"+file);
                if(samples.size()>=12)break;
            }
        }
        if(samples.isEmpty())add("pack_icon.png");
        break;
    }
    return samples;
}

QString Backend::toggleTexturePack(const QString &id,bool enable) {
    auto doc=activePacks();
    if(!doc.isArray())return "Could not read Bedrock’s global pack settings.";
    auto array=doc.array();
    QVariantMap pack;
    // Only replace packs listed in the launcher. Keep Celestial and other Bedrock resources.
    QSet<QUuid> remove;
    for(const auto &item:texturePacks()){
        const auto info=item.toMap();
        const auto candidate=info["id"].toString();
        if(candidate==id)pack=info;
        if(enable || candidate==id)remove.insert(QUuid(candidate));
    }
    if(pack.isEmpty())return "Pack not found. Refresh the list.";
    for(int i=array.size()-1;i>=0;--i)
        if(remove.contains(QUuid(array[i].toObject()["pack_id"].toString())))array.removeAt(i);
    if(enable)array.prepend(QJsonObject{{"pack_id",id},{"version",QJsonArray::fromVariantList(pack["version"].toList())}});
    QSaveFile out(config());
    auto bytes=QJsonDocument(array).toJson();
    if(!QDir().mkpath(base()+"minecraftpe") || !out.open(QIODevice::WriteOnly) ||
        out.write(bytes)!=bytes.size() || !out.commit())return "Could not save pack settings.";
    return {};
}

void Backend::openTextureFolder() {
    if(QDir().mkpath(folder()))QDesktopServices::openUrl(QUrl::fromLocalFile(folder()));
}

QString Backend::importTexturePack(const QUrl &url) {
    const QString invalid="Choose a valid Bedrock resource pack (.mcpack or .zip).";
    if(!url.isLocalFile())return invalid;
    std::unique_ptr<archive,decltype(&archive_read_free)> reader(archive_read_new(),archive_read_free);
    auto *a=reader.get();
    archive_read_support_format_zip(a);
    if(archive_read_open_filename(a,QFile::encodeName(url.toLocalFile()),65536)!=ARCHIVE_OK)return invalid;
    if(!QDir().mkpath(folder()))return "Could not create the resource pack folder.";
    QTemporaryDir temp(folder()+"/.import-XXXXXX");
    if(!temp.isValid())return "Could not create a temporary folder.";
    archive_entry *entry=nullptr;
    qint64 total=0;
    int count=0,status;
    char buffer[65536];
    while((status=archive_read_next_header(a,&entry))==ARCHIVE_OK){
        if(++count>50000)return "Too many files in this pack.";
        QString path=QString::fromUtf8(archive_entry_pathname(entry)).replace('\\','/');
        if(path.startsWith('/') || path.split('/').contains("..") || archive_entry_symlink(entry) ||
           archive_entry_hardlink(entry))return invalid;
        if(archive_entry_filetype(entry)==AE_IFDIR)continue;
        if(archive_entry_filetype(entry)!=AE_IFREG)return invalid;
        QFile out(temp.filePath(path));
        if(!QDir().mkpath(QFileInfo(out).absolutePath()) || !out.open(QIODevice::WriteOnly|QIODevice::NewOnly))return invalid;
        la_ssize_t n;
        while((n=archive_read_data(a,buffer,sizeof buffer))>0){
            total+=n;
            if(total>1024LL*1024*1024)return "Unpacked size exceeds 1 GB.";
            if(out.write(buffer,n)!=n)return "Could not write pack files.";
        }
        if(n<0 || !out.flush())return invalid;
    }
    if(status!=ARCHIVE_EOF)return invalid;
    QDir dir(temp.path());
    if(!dir.exists("manifest.json")){
        auto dirs=dir.entryList(QDir::Dirs|QDir::NoDotAndDotDot);
        dirs.removeAll("__MACOSX");
        if(dirs.size()!=1 || !dir.cd(dirs.first()))return invalid;
    }
    auto header=readPack(dir);
    if(header.isEmpty())return invalid;
    const auto id=header["uuid"].toString();
    for(auto item:texturePacks())if(item.toMap()["id"]==id)return "This pack is already installed.";
    QString name=QFileInfo(url.toLocalFile()).completeBaseName();
    if(name.startsWith('.') || name.isEmpty())name="Pack";
    if(!QDir().rename(dir.absolutePath(),folder()+"/"+name+"-"+id.left(8)))return "Could not install this pack.";
    if(dir.absolutePath()==temp.path())temp.setAutoRemove(false);
    return {};
}

QString Backend::installButton() {
    return installBundledPack("Button",buttonId,{1,1,2});
}

QString Backend::installSolar() {
    return installBundledPack("Solar","de125d9a-51d8-48a3-b742-80fc970b9790",{1,2,1});
}

QString Backend::installEclipse() {
    return installBundledPack("Eclipse","decfea67-63f4-4a99-bcbe-bba98b8fe715",{1,2,1});
}

QString Backend::installBundledPack(const QString &name, const QString &id, const QJsonArray &version) {
    const auto filename="Celestial-"+name;
    const auto installed=folder()+"/"+filename+"-"+id.left(8);
    bool upgrade=false;
    for(const auto &entry:texturePacks()){
        const auto pack=entry.toMap();
        if(pack["id"].toString()!=id)continue;
        const auto old=QJsonArray::fromVariantList(pack["version"].toList());
        if(old==version)return {};
        const auto previous = id==buttonId ? QJsonArray{1,1,1} : QJsonArray{1,2,0};
        if(old!=QJsonArray{1,0,0} && old!=QJsonArray{1,1,0} && old!=previous)return {};
        if(readPack(QDir(installed))["uuid"]!=id)return {};
        upgrade=true;
    }
    QTemporaryDir temp;
    const auto file=temp.filePath(filename+".mcpack");
    if(!temp.isValid() || !QFile::copy(":/"+filename+".mcpack",file))
        return "Unable to prepare the bundled "+name+" pack.";
    if(!upgrade)return importTexturePack(QUrl::fromLocalFile(file));

    // Back up the previous bundled installation, preserving any local changes.
    auto configDoc=activePacks();
    if(!configDoc.isArray())return "Cannot update "+name+" while pack settings are unreadable.";
    auto packs=configDoc.array();
    for(int i=0;i<packs.size();++i){
        auto item=packs.at(i).toObject();
        if(QUuid(item["pack_id"].toString())!=QUuid(id))continue;
        item["version"]=version;
        packs[i]=item;
    }
    const auto backup=base()+"celestial-backups/"+name+"-"+QUuid::createUuid().toString(QUuid::Id128);
    if(!QDir().mkpath(base()+"celestial-backups") || !QDir().rename(installed,backup))
        return "Unable to back up "+name+".";
    auto error=importTexturePack(QUrl::fromLocalFile(file));
    if(error.isEmpty() && packs!=configDoc.array()){
        QSaveFile out(config());
        const auto bytes=QJsonDocument(packs).toJson();
        if(!out.open(QIODevice::WriteOnly) || out.write(bytes)!=bytes.size() || !out.commit()){
            QDir().rename(installed,backup+"-staged");
            error="Could not update "+name+" settings.";
        }
    }
    if(!error.isEmpty() && !QDir().rename(backup,installed))
        return "Previous "+name+" pack saved at "+backup;
    return error;
}
