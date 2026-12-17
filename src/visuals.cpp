#include "backend.h"
#include "visuals.h"
#include "../runtime/glint.h"
#include "../runtime/fire.h"
#include <QBuffer>
#include <QImage>
#include <QJsonArray>
#include <QJsonDocument>
#include <QSaveFile>
#include <QStandardPaths>
#include <QVersionNumber>
#include <QtEndian>

namespace {
QByteArray resource(const QString &file) {
    QFile f(":/visuals/"+file);
    return f.open(QIODevice::ReadOnly)?f.readAll():QByteArray{};
}
bool writeFile(const QString &path,const QByteArray &data){
    if(data.isEmpty() || !QDir().mkpath(QFileInfo(path).absolutePath()))return false;
    QSaveFile f(path);
    return f.open(QIODevice::WriteOnly) && f.write(data)==data.size() && f.commit();
}
QJsonArray catalog(){
    static const auto list=QJsonDocument::fromJson(resource("modules.json")).array();
    return list;
}
}

namespace Visuals {
// Development packs keep the same UUID and activation while Bedrock reloads their
// contents on world entry. Only migrate a previous Celestial install at startup.
QString folder(const QString &base,const QString &kind,const QString &name,const QString &uuid,bool migrate){
    const auto old=base+"/"+kind+"/"+name;
    const auto current=base+"/development_"+kind+"/"+name;
    auto ours=[&](const QString &path){
        QFile manifest(path+"/manifest.json");
        return !QFileInfo(path).isSymLink() && manifest.open(QIODevice::ReadOnly)
            && QJsonDocument::fromJson(manifest.readAll()).object()["header"].toObject()["uuid"]==uuid;
    };
    if(QFileInfo::exists(current))
        return ours(current) && !QFileInfo::exists(old)?current:QString{};
    if(!migrate || !QDir().mkpath(base+"/development_"+kind))return {};
    if(QFileInfo::exists(old) && (!ours(old) || !QDir().rename(old,current)))return {};
    return current;
}
}

QVariantMap Backend::glyphs() const {
    static const auto icons=QJsonDocument::fromJson(resource("glyphs.json")).object().toVariantMap();
    return icons;
}

QVariantList Backend::crosshairs() const {
    static const auto styles=QJsonDocument::fromJson(resource("crosshairs.json")).array().toVariantList();
    return styles;
}

bool Visuals::setCrosshair(const QString &folder,bool enabled){
    if(folder.isEmpty())return false;
    auto apply=[&](const QString &relative,const QString &asset){
        const auto path=folder+"/"+relative;
        if(enabled)return writeFile(path,resource(asset));
        return !QFile::exists(path) || QFile::remove(path);
    };
    // The cursor renderer lives on a separate screen in current Bedrock builds.
    const bool ui=apply("ui/hud_crosshair_overlay.json","hud_crosshair_overlay.json");
    const bool texture=apply("textures/ui/cross_hair.png","transparent.png");
    return ui && texture;
}

QVariantList Backend::menuThemes() const {
    auto themes=QJsonDocument::fromJson(resource("themes.json")).array().toVariantList();
    QFile logo(":/celestial.svg");
    if(!logo.open(QIODevice::ReadOnly))return themes;
    const auto svg=logo.readAll();
    for(auto &entry:themes){
        auto theme=entry.toMap();
        auto icon=svg;
        icon.replace("#488fff",theme["accent"].toByteArray());
        icon.replace("#acd6ff",theme["light"].toByteArray());
        theme["logo"]="data:image/svg+xml;base64,"+QString::fromLatin1(icon.toBase64());
        entry=theme;
    }
    return themes;
}

QVariantList Backend::visualModules() const {return catalog().toVariantList();}

QString Backend::textureFeedback(const QString &id,int choice) const {
    const auto path=id=="fire"?fireFile:glintFile;
    if(path.isEmpty())return {};
    QFile response(path+".result");
    if(!response.open(QIODevice::ReadOnly))return {};
    const auto data=response.read(2);
    if(data.size()!=2 || data[0]!=choice)return {};
    const int mask=data[1];
    if(!mask)return "No separate textures found. Saved for the next world entry.";
    if(id=="fire" && !(mask&15))return "Only static fire textures loaded. Animated fire updates on world entry.";
    if((id=="fire" && (mask&15)!=15) || (id=="glint" && mask!=3))
        return "Some textures updated live. The rest load on world entry.";
    return "Live textures updated.";
}

QString Backend::updateVisual(const QString &id,const QString &effects,int cape){
    const auto data=QStandardPaths::writableLocation(QStandardPaths::GenericDataLocation)+"/mcpelauncher";
    const auto base=data+"/games/com.mojang";
    const auto selected=QJsonDocument::fromJson(effects.toUtf8()).object();
    for(const auto &entry:catalog()){
        const auto item=entry.toObject();
        if(item["id"]!=id)continue;
        if(!monitoring() && !active && glintFile.isEmpty())return "Saved for your next game.";
        if(item.contains("key"))return "Saved for the next game launch.";
        const auto game=gameDirectory(QDir(data+"/versions"));
        if(!refreshVisualPack(game,data,cape,selected))return "Saved for the next game launch.";
        if(id=="fire" && !fireFile.isEmpty())QFile::remove(fireFile+".result");
        if(id=="glint" && !glintFile.isEmpty())QFile::remove(glintFile+".result");
        // Rebuilding the on-disk pack also replaces the two sets of markers.
        const bool fire=!fireFile.isEmpty() && Visuals::prepareFire(game,base,selected["fire"].toInt()==1,fireFile);
        const bool glint=!glintFile.isEmpty() && Visuals::prepareGlint(game,base,selected["glint"].toInt(),glintFile);
        if((id=="fire" && fire) || (id=="glint" && glint))
            return {}; // The menu polls for the renderer’s result.
        return "Saved for the next world entry.";
    }
    return "Unknown visual setting.";
}

bool Backend::applyOptions(const QString &base,const QJsonObject &effects){
    const auto root=base+"/minecraftpe/";
    QJsonObject wanted;
    for(const auto &entry:catalog()){
        const auto item=entry.toObject();
        const int index=effects.value(item["id"].toString()).toInt()-1;
        const auto values=item["values"].toArray();
        if(index>=0 && index<values.size())wanted[item["key"].toString()]=values[index];
    }
    QFile record(root+"celestial-options.json");
    QJsonObject previous;
    if(record.exists()){
        if(!record.open(QIODevice::ReadOnly))return false;
        const auto json=QJsonDocument::fromJson(record.readAll());
        if(!json.isObject())return false;
        previous=json.object();
        record.close();
    }
    if(previous.isEmpty() && wanted.isEmpty())return true;
    QFile f(root+"options.txt");
    if(!f.open(QIODevice::ReadOnly))return false;
    const auto raw=f.readAll();
    f.close();
    auto lines=raw.split('\n');
    auto next=previous;
    for(auto &line:lines){
        int split=line.indexOf(':');
        if(split<1)continue;
        const auto key=QString::fromUtf8(line.left(split));
        const auto value=QString::fromUtf8(line.mid(split+1)).trimmed();
        const auto old=previous.value(key).toObject();
        const bool owned=old.contains("original") && old.value("applied").toString()==value;
        QString replacement;
        if(wanted.contains(key)){
            replacement=wanted.take(key).toString();
            next[key]=QJsonObject{{"original",owned?old["original"].toString():value},{"applied",replacement}};
        }else{
            next.remove(key);
            if(!owned)continue; // Respect changes made from Bedrock's own settings screen.
            replacement=old["original"].toString();
        }
        line=line.left(split+1)+replacement.toUtf8()+(line.endsWith('\r')?"\r":"");
    }
    const auto updated=lines.join('\n');
    if(updated!=raw && !writeFile(f.fileName(),updated))return false;
    if(!writeFile(record.fileName(),QJsonDocument(next).toJson())){
        if(updated!=raw)writeFile(f.fileName(),raw);
        return false;
    }
    return wanted.isEmpty();
}

namespace Visuals {
static QByteArray readAsset(const QString &pack,const QString &section,const QString &name) {
    QFile loose(pack+"/"+section+"/"+name);
    if (loose.open(QIODevice::ReadOnly)) return loose.readAll();

    // Bedrock 26 archives use a 16-byte header and 256-byte directory entries.
    QFile archive(pack+"/__brarchive/"+section+".brarchive");
    if (!archive.open(QIODevice::ReadOnly)) return {};
    const auto header = archive.read(16);
    if (header.size()!=16 || !header.startsWith(QByteArray::fromHex("7d2725b1a0527026"))) return {};
    const auto count = qFromLittleEndian<quint32>(header.constData()+8);
    const qint64 base = 16 + 256LL*count;
    if (base > archive.size()) return {};
    const auto filename = name.toUtf8();
    if (filename.size()>247) return {};
    char entry[256];
    for (quint32 i=0; i<count; ++i) {
        if (archive.read(entry,256)!=256) return {};
        if (quint8(entry[0])!=filename.size() || QByteArrayView(entry+1,filename.size())!=filename) continue;
        const auto offset = base + qFromLittleEndian<quint32>(entry+248);
        const auto size = qFromLittleEndian<quint32>(entry+252);
        if (size > 4194304 || offset+size > archive.size() || !archive.seek(offset)) return {};
        return archive.read(size);
    }
    return {};
}

static QByteArray gameAsset(const QString &game,const QString &section,const QString &name){
    QDir assets(game+"/assets/assets/resource_packs");
    QVersionNumber latest;
    auto data = readAsset(assets.filePath("vanilla"),section,name);
    for (const auto &dir : assets.entryList({"vanilla_*"},QDir::Dirs)) {
        auto version = QVersionNumber::fromString(dir.mid(8));
        if (version <= latest) continue;
        auto candidate = readAsset(assets.filePath(dir),section,name);
        if (!candidate.isEmpty()) {
            latest=version;
            data=candidate;
        }
    }
    return data;
}

QJsonObject readGameJson(const QString &game,const QString &section,const QString &name){
    return QJsonDocument::fromJson(gameAsset(game,section,name)).object();
}

static bool supportsLiveTextures(const QString &base){
    // Unknown global packs may supply their own defaults. Leave those intact.
    QFile config(base+"/minecraftpe/global_resource_packs.json");
    if(!config.open(QIODevice::ReadOnly))return false;
    const auto list=QJsonDocument::fromJson(config.readAll());
    if(!list.isArray())return false;
    for(const auto &entry:list.array()){
        const auto id=entry.toObject()["pack_id"].toString();
        if(id!="67a6557b-0563-4b3a-a418-b12c793bad41" && id!="decfea67-63f4-4a99-bcbe-bba98b8fe715" &&
           id!="de125d9a-51d8-48a3-b742-80fc970b9790" && id!="02638ae3-3a47-4a5a-81da-2bd168deac82")return false;
    }
    return true;
}

bool prepareFire(const QString &game,const QString &base,bool low,const QString &file){
    if(!supportsLiveTextures(base))return false;
    const auto dir=base+"/development_resource_packs/CelestialCapes/textures/blocks/";
    const QString names[FIRE_COUNT]={"fire_0.png","fire_1.png","soul_fire_0.png","soul_fire_1.png",
                                     "fire_0_placeholder.png","fire_1_placeholder.png"};
    QByteArray raw(1,char(low)),png[FIRE_COUNT];
    for(int i=0;i<FIRE_COUNT;++i){
        const auto source=low?resource("blocks/"+names[i]):gameAsset(game,"textures/blocks",names[i]);
        auto image=QImage::fromData(source).convertToFormat(QImage::Format_RGBA8888);
        const int size=fireOffset(i+1)-fireOffset(i);
        if(image.width()!=FIRE_WIDTH || image.sizeInBytes()!=size)return false;
        memcpy(image.bits()+size-16,fireMark[i],16);
        raw.append(reinterpret_cast<const char *>(image.constBits()),size);
        QBuffer out(&png[i]);
        if(!out.open(QIODevice::WriteOnly) || !image.save(&out,"PNG"))return false;
    }
    for(int i=0;i<FIRE_COUNT;++i)
        if(!writeFile(dir+names[i],png[i]))return false;
    return writeFile(file,raw);
}

bool prepareGlint(const QString &game,const QString &base,int selection,const QString &file){
    if(selection<0 || selection>5 || !supportsLiveTextures(base))return false;
    const auto dir=base+"/development_resource_packs/CelestialCapes/textures/misc/";
    const QString names[]={"enchanted_actor_glint.png","enchanted_item_glint.png"};
    QByteArray raw(1,char(selection)),png[2];
    for(int i=0;i<2;++i){
        const auto source=selection?resource(QString("glint-%1.png").arg(selection))
                                   :gameAsset(game,"textures/misc",names[i]);
        auto image=QImage::fromData(source).convertToFormat(QImage::Format_RGBA8888);
        if(image.size()!=QSize(GLINT_SIDE,GLINT_SIDE))return false;
        memcpy(image.bits()+GLINT_BYTES-16,glintMark[i],16);
        raw.append(reinterpret_cast<const char *>(image.constBits()),GLINT_BYTES);
        QBuffer out(&png[i]);
        if(!out.open(QIODevice::WriteOnly) || !image.save(&out,"PNG"))return false;
    }
    return writeFile(dir+names[0],png[0]) && writeFile(dir+names[1],png[1]) && writeFile(file,raw);
}

bool applyPack(const QString &game,const QString &folder,QJsonObject &desc,const QJsonObject &settings){
    // Replace only the files owned by these modules. The cape and badge files share this pack.
    auto put=[&](QString relative,bool enabled,const QByteArray &bytes){
        const auto path=folder+"/"+relative;
        if(!enabled)return !QFile::exists(path) || QFile::remove(path);
        return writeFile(path,bytes);
    };
    const bool fire=settings.value("fire").toInt()==1;
    for(const auto &file:QDir(":/visuals/blocks").entryList({"*.png"},QDir::Files)){
        if(!put("textures/blocks/"+file,fire,resource("blocks/"+file)))return false;
    }
    int glint=settings.value("glint").toInt();
    auto sheen=resource(QString("glint-%1.png").arg(glint));
    for(auto file:{"enchanted_actor_glint.png","enchanted_item_glint.png"})
        if(!put("textures/misc/"+QString(file),glint>=1 && glint<=5,sheen))return false;

    const int block=settings.value("block").toInt();
    const auto conditions=QJsonDocument::fromJson(resource("guard-conditions.json")).array();
    const bool guarding=block>=1 && block<=conditions.size();
    if(guarding){
        auto animations=desc["animations"].toObject();
        animations["celestial_guard"]="animation.celestial.guard";
        desc["animations"]=animations;
        auto scripts=desc["scripts"].toObject();
        auto animate=scripts["animate"].toArray();
        animate.append(QJsonObject{{"celestial_guard",conditions.at(block-1)}});
        scripts["animate"]=animate;
        desc["scripts"]=scripts;
    }
    if(!put("animations/celestial_guard.animation.json",guarding,resource("guard.json")))return false;

    const auto colors=QJsonDocument::fromJson(resource("hurt.json")).array();
    const int tint=settings.value("hurt").toInt();
    const bool hurt=tint>=1 && tint<=colors.size();
    for(const auto &name:{QString("player.render_controllers.json"),QString("armor.player.render_controllers.json")}){
        QJsonObject doc;
        if(hurt){
            doc=readGameJson(game,"render_controllers",name);
            auto controllers=doc["render_controllers"].toObject();
            if(controllers.isEmpty() && name.startsWith("player."))return false;
            for(const auto &key:controllers.keys()){
                if(key!="controller.render.player.first_person" && key!="controller.render.player.third_person"
                   && key!="controller.render.armor.player")continue;
                auto controller=controllers[key].toObject();
                controller["is_hurt_color"]=colors.at(tint-1);
                controllers[key]=controller;
            }
            if(!controllers.isEmpty())doc["render_controllers"]=controllers;
        }
        if(!put("render_controllers/"+name,hurt && !doc.isEmpty(),QJsonDocument(doc).toJson()))return false;
    }
    return true;
}
}
