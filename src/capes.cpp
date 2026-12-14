#include "backend.h"
#include <QBuffer>
#include <QtEndian>
#include <QStandardPaths>
#include <QImage>
#include <QImageReader>
#include <QJsonArray>
#include <QJsonDocument>
#include <QJsonObject>
#include <QPainter>
#include <QSaveFile>
#include <QVersionNumber>
#include <cmath>

namespace {
const QString packId = "67a6557b-0563-4b3a-a418-b12c793bad41";
const QString controllerId = "controller.render.celestial.cape";

const QString happyCat = ":/happy-cat.gif";

QImage face(int design) {
    if (design>=3) return QImage(happyCat).copy(2,0,160,256);
    QImage image(160,256,QImage::Format_ARGB32);
    image.fill(QColor("#0b101b"));
    QPainter p(&image);
    p.setRenderHint(QPainter::Antialiasing);
    if (design == 1) {
        QRadialGradient glow(80,110,140);
        glow.setColorAt(0,QColor("#193867"));
        glow.setColorAt(1,QColor("#080e1a"));
        p.fillRect(image.rect(),glow);
        p.setPen(QPen(QColor("#407ecb"),3));
        p.drawRect(6,6,148,244);
        p.drawImage(QRect(20,52,120,120),QImage(":/celestial.svg").scaled(120,120,Qt::KeepAspectRatio,Qt::SmoothTransformation));
        for (int i : {-1,0,1}) {
            p.save();
            p.translate(80+20*i,208);
            p.rotate(45);
            int size = i ? 3 : 5;
            p.fillRect(-size,-size,size*2,size*2,QColor("#83bcff"));
            p.restore();
        }
    } else {
        // Portrait crop of the launcher's moon, seeded stars and stepped hills.
        p.scale(1.6,1.6);
        p.translate(-339,0);
        QRadialGradient sky(389,61,200);
        sky.setColorAt(0,QColor("#4382df"));
        sky.setColorAt(.45,QColor("#1c3868"));
        sky.setColorAt(1,QColor("#111925"));
        p.fillRect(339,0,100,160,sky);
        qint64 seed=42;
        auto random = [&] { seed=seed*16807%2147483647; return seed/2147483647.; };
        for (int j=0;j<155;j++) {
            QColor star(random()>.7 ? "#c3deff" : "#6c93ce");
            double x=245+random()*215;
            p.fillRect(QRectF(x,random()*140,1.6,1.6),star);
        }
        p.setPen(Qt::NoPen);
        p.setBrush(QColor("#d7eaff"));
        p.drawEllipse(QPoint(389,61),34,34);
        p.setRenderHint(QPainter::Antialiasing,false);
        const QColor hills[] = {QColor("#295192"),QColor("#172e57"),QColor("#0b1426")};
        for (int k=0;k<3;k++) for (int i=214;i<470;i+=9) {
            double h=90+20*k+std::sin(i/47.+k)*21+std::sin(i/18.)*7+random()*8;
            p.fillRect(i,int(h/7)*7,9,160,hills[k]);
        }
    }
    return image;
}

bool save(const QString &path, const QJsonDocument &doc) {
    QSaveFile output(path);
    const auto bytes = doc.toJson();
    return output.open(QIODevice::WriteOnly) && output.write(bytes)==bytes.size() && output.commit();
}

QImage capeAtlas(int design) {
    QImage atlas(1024,512,QImage::Format_RGBA8888);
    atlas.fill(design ? QColor("#101c31") : QColor(Qt::transparent));
    if (design) {
        QPainter painter(&atlas);
        const auto art=face(design);
        painter.drawImage(16,16,art);
        painter.drawImage(192,16,art);
    }
    // Identification strip outside the cape UVs, also present on the transparent cape.
    const QColor mark[]={Qt::magenta,Qt::cyan,Qt::yellow,Qt::blue};
    for (int i=0;i<4;i++) atlas.setPixelColor(1020+i,511,mark[i]);
    return atlas;
}

QByteArray playerDefinition(const QString &pack) {
    QFile loose(pack + "/entity/player.entity.json");
    if (loose.open(QIODevice::ReadOnly)) return loose.readAll();

    // Bedrock 26 archives use a 16-byte header and 256-byte directory entries.
    QFile archive(pack + "/__brarchive/entity.brarchive");
    if (!archive.open(QIODevice::ReadOnly)) return {};
    const auto header = archive.read(16);
    if (header.size()!=16 || !header.startsWith(QByteArray::fromHex("7d2725b1a0527026"))) return {};
    const auto count = qFromLittleEndian<quint32>(header.constData()+8);
    const qint64 base = 16 + 256LL*count;
    if (base > archive.size()) return {};
    for (quint32 i=0; i<count; ++i) {
        const auto entry = archive.read(256);
        if (entry.size()!=256) return {};
        if (entry[0]!=18 || entry.mid(1,18)!="player.entity.json") continue;
        const auto offset = base + qFromLittleEndian<quint32>(entry.constData()+248);
        const auto size = qFromLittleEndian<quint32>(entry.constData()+252);
        if (size > 4194304 || offset+size > archive.size() || !archive.seek(offset)) return {};
        return archive.read(size);
    }
    return {};
}

bool buildPack(const QString &game, const QString &folder, int design) {
    // Resolve the most recent installed player definition without changing game assets.
    QDir assets(game+"/assets/assets/resource_packs");
    QVersionNumber latest;
    auto player = playerDefinition(assets.filePath("vanilla"));
    for (const auto &dir : assets.entryList({"vanilla_*"},QDir::Dirs)) {
        auto version = QVersionNumber::fromString(dir.mid(8));
        if (version <= latest) continue;
        auto candidate = playerDefinition(assets.filePath(dir));
        if (!candidate.isEmpty()) {
            latest=version;
            player=candidate;
        }
    }
    auto root=QJsonDocument::fromJson(player).object();
    auto entity=root["minecraft:client_entity"].toObject();
    auto desc=entity["description"].toObject();
    auto textures=desc["textures"].toObject();
    auto controllers=desc["render_controllers"].toArray();
    if (desc["identifier"]!="minecraft:player" || controllers.isEmpty() ||
        !desc["geometry"].toObject().contains("cape") || !desc["materials"].toObject().contains("cape")) return false;
    textures["celestial"]="textures/entity/celestial_live";
    controllers.append(QJsonObject{{controllerId,
        "query.is_local_player && !variable.is_first_person && !variable.map_face_icon && !query.is_spectator && !query.is_invisible && !query.has_cape && query.armor_texture_slot(1) != 5"}});
    desc["textures"]=textures;
    desc["render_controllers"]=controllers;
    entity["description"]=desc;
    root["minecraft:client_entity"]=entity;
    auto controller=QJsonDocument::fromJson(R"({
        "format_version":"1.8.0",
        "render_controllers":{"controller.render.celestial.cape":{
            "rebuild_animation_matrices":true,
            "geometry":"Geometry.cape",
            "materials":[{"*":"Material.cape"}],
            "textures":["Texture.celestial"]
        }}
    })");
    const QJsonArray version{2,0,0};
    QJsonObject header{{"name","Celestial Capes"},{"description","Local third-person cape"},
                       {"uuid",packId},{"version",version},{"min_engine_version",QJsonArray{1,21,90}}};
    QJsonObject module{{"type","resources"},{"uuid","50e8944d-38a7-42d1-943d-25857d9db87c"},{"version",version}};
    QJsonObject manifest{{"format_version",2},{"header",header},{"modules",QJsonArray{module}}};
    QDir pack(folder);
    for (const auto &sub : {"textures/entity","entity","render_controllers"})
        if (!pack.mkpath(sub)) return false;
    QSaveFile png(pack.filePath("textures/entity/celestial_live.png"));
    if (!png.open(QIODevice::WriteOnly) || !capeAtlas(design).save(&png,"PNG") || !png.commit()) return false;
    return save(pack.filePath("entity/player.entity.json"),QJsonDocument(root))
        && save(pack.filePath("render_controllers/celestial.render_controllers.json"),controller)
        && save(pack.filePath("manifest.json"),QJsonDocument(manifest));
}
}

QString Backend::capePreview(int design) const {
    QByteArray bytes;
    QBuffer buffer(&bytes);
    buffer.open(QIODevice::WriteOnly);
    face(design).save(&buffer,"PNG");
    return "data:image/png;base64,"+QString::fromLatin1(bytes.toBase64());
}

QString Backend::capeFile() {
    return QStandardPaths::writableLocation(QStandardPaths::isTestModeEnabled() ? QStandardPaths::TempLocation : QStandardPaths::RuntimeLocation)+"/celestial-cape.rgba";
}

bool Backend::selectCape(int design) {
    if (design<0 || design>3) return false;
    QSaveFile out(capeFile());
    const auto atlas=capeAtlas(design);
    if (!out.open(QIODevice::WriteOnly) || !out.putChar(char(design))
        || out.write(reinterpret_cast<const char*>(atlas.constBits()),atlas.sizeInBytes())!=atlas.sizeInBytes()) return false;
    if (design>=3) {
        QImageReader reader(happyCat);
        if (reader.imageCount()!=157) return false;
        for (int i=0;i<157;++i) {
            const auto frame=reader.read();
            const int delay=reader.nextImageDelay();
            if (frame.size()!=QSize(164,256) || delay<1 || delay>255 || !out.putChar(char(delay))) return false;
            const QImage image=frame.copy(2,0,160,256).convertToFormat(QImage::Format_RGBA8888);
            if (image.size()!=QSize(160,256) ||
                out.write(reinterpret_cast<const char*>(image.constBits()),image.sizeInBytes())!=image.sizeInBytes()) return false;
        }
    }
    return out.commit();
}

bool Backend::applyCape(const QString &game, const QString &data, int design) {
    if (design<0 || design>3) return false;
    const QString base=data+"/games/com.mojang/";
    QFile config(base+"minecraftpe/global_resource_packs.json");
    QJsonArray packs;
    if (config.exists()) {
        if (!config.open(QIODevice::ReadOnly)) return false;
        auto doc=QJsonDocument::fromJson(config.readAll());
        config.close();
        if (!doc.isArray()) return false;
        packs=doc.array();
    }
    auto original=packs;
    for (int i=packs.size()-1;i>=0;--i)
        if (packs.at(i).toObject()["pack_id"]==packId) packs.removeAt(i);
    {
        if (!buildPack(game,base+"resource_packs/CelestialCapes",design)) return false;
        packs.prepend(QJsonObject{{"pack_id",packId},{"version",QJsonArray{2,0,0}}});
    }
    return packs==original || (QDir().mkpath(base+"minecraftpe") && save(config.fileName(),QJsonDocument(packs)));
}
