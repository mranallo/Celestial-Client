#include "backend.h"
#include <QBuffer>
#include "visuals.h"
#include <QStandardPaths>
#include <QImage>
#include <QImageReader>
#include <QJsonArray>
#include <QJsonDocument>
#include <QJsonObject>
#include <QPainter>
#include <QSaveFile>

#include <cmath>

namespace {
const QString packId = "67a6557b-0563-4b3a-a418-b12c793bad41";
const QString controllerId = "controller.render.celestial.cape";

QString animationPath(int design) {
    if (design==3) return ":/happy-cat.gif";
    if (design==5) return ":/pop-cat.gif";
    return {};
}

QImage catFace(const QImage &frame) {
    if (frame.isNull()) return {};
    const auto scaled=frame.scaled(160,256,Qt::KeepAspectRatioByExpanding,Qt::SmoothTransformation);
    return scaled.copy((scaled.width()-160)/2,(scaled.height()-256)/2,160,256);
}

// Draw at half resolution to keep the sun, cliffs and reflection on a crisp pixel grid.
QImage solarFace() {
    QImage sky(80,128,QImage::Format_RGB32);
    QPainter p(&sky);
    QLinearGradient dusk(0,0,0,91);
    dusk.setColorAt(0,QColor("#130f29")); dusk.setColorAt(.35,QColor("#492045"));
    dusk.setColorAt(.7,QColor("#de4831")); dusk.setColorAt(1,QColor("#ffae36"));
    p.fillRect(sky.rect(),dusk);
    QRadialGradient corona(40,53,47);
    corona.setColorAt(0,QColor("#fffb94")); corona.setColorAt(.46,QColor("#ff8b12"));
    corona.setColorAt(.71,QColor(254,76,8,106)); corona.setColorAt(1,Qt::transparent);
    p.fillRect(sky.rect(),corona);
    auto band=[&](int x,int y,int width,const char *color){p.fillRect(x,y,width,1,QColor(color));};
    for (auto point : {QPoint(6,25),{19,13},{30,6},{52,17},{68,9},{74,30},{25,23},{57,5},{14,36},{64,38}}) {
        band(point.x(),point.y(),1,"#ffd09a");
    }
    auto sparkle=[&](int x,int y){
        band(x-1,y,3,"#ffda77");p.fillRect(x,y-2,1,5,QColor("#ffda77"));band(x,y,1,"#fffbd7");
    };
    sparkle(12,9);sparkle(61,24);sparkle(73,45);
    p.setPen(Qt::NoPen);
    for(int n=0;n<16;n++){
        p.save();p.translate(40,53);p.rotate(n*22.5);
        const int length=n%4==0?34:n%2==0?30:26;
        p.setBrush(QColor("#ffcd48"));
        p.drawPolygon(QPolygon{{-2,-22},{0,-length},{2,-22}});
        p.restore();
    }
    const QPoint sun(40,53);
    p.setBrush(QColor("#ffe05b"));p.drawEllipse(sun,21,21);
    p.setBrush(QColor("#fd7319"));p.drawEllipse(sun,20,20);
    QLinearGradient light(0,35,0,71);
    light.setColorAt(0,QColor("#ffffde"));light.setColorAt(.60,QColor("#fff68b"));
    light.setColorAt(1,QColor("#ffce3c"));p.setBrush(light);p.drawEllipse(sun,18,18);
    for(int side : {0,1}){
        p.save();
        if(side){p.translate(80,-9);p.scale(-1,1);}
        band(0,67,22,"#ff9745");band(5,66,10,"#ff9745");band(9,70,19,"#ffb057");
        band(0,71,18,"#b84538");band(20,74,12,"#ffae49");p.restore();
    }
    // Reflected sunlight widens across the lake toward the viewer.
    QLinearGradient water(0,88,0,128);water.setColorAt(0,QColor("#f5692e"));water.setColorAt(1,QColor("#381633"));
    p.fillRect(0,88,80,40,water);
    for(int y=88;y<123;y++){
        int radius=4+(y-88)/3, x=40+(y*11%7)-3;
        if(y%3!=0)band(x-radius,y,radius*2,"#ff8121");
        if(y%4!=1)band(x-radius/2,y,1+radius,"#ffbf35");
        if(y%3==1)band(x-2,y,5,"#fff298");
    }
    for(int layer=0;layer<3;layer++){
        const QColor shade[] = {QColor("#a93130"),QColor("#551b36"),QColor("#190f28")};
        const QColor rim[] = {QColor("#ff9041"),QColor("#e64c25"),QColor("#a82b30")};
        for(int x=0;x<80;x++){
            int edge=std::min(x,79-x);
            int y=65+layer*6+int(edge*(.64+layer*.29)+5*std::sin(x*.21+layer*2)+1.7*std::cos(x*.55+layer));
            int bottom=88+layer*5+int(std::cos(x*.28));
            if(layer==2)bottom=128;
            if(y>=bottom)continue;
            p.fillRect(x,y,1,bottom-y,shade[layer]);p.fillRect(x,y,1,1,rim[layer]);
        }
    }
    p.end();
    return sky.scaled(160,256,Qt::IgnoreAspectRatio,Qt::FastTransformation);
}

void drawBanner(QPainter &p) {
    QRadialGradient sky(389,61,200);
    sky.setColorAt(0,QColor("#4382df"));
    sky.setColorAt(.45,QColor("#1c3868"));
    sky.setColorAt(1,QColor("#111925"));
    p.fillRect(0,0,464,160,sky);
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

QImage face(int design) {
    if (design==4) return solarFace();
    if (design==6) return QImage(":/button.png");
    const auto path=animationPath(design);
    if (!path.isEmpty()) return catFace(QImage(path));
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
        drawBanner(p);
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

bool buildPack(const QString &game, const QString &folder, int design,const QJsonObject &effects) {
    // Resolve the most recent installed player definition without changing game assets.
    auto root=Visuals::readGameJson(game,"entity","player.entity.json");
    auto entity=root["minecraft:client_entity"].toObject();
    auto desc=entity["description"].toObject();
    auto textures=desc["textures"].toObject();
    auto controllers=desc["render_controllers"].toArray();
    if (desc["identifier"]!="minecraft:player" || controllers.isEmpty() ||
        !desc["geometry"].toObject().contains("cape") || !desc["materials"].toObject().contains("cape")) return false;
    textures["celestial"]="textures/entity/celestial_live";
    controllers.append(QJsonObject{{controllerId,
        "query.is_local_player && !variable.is_first_person && !variable.map_face_icon && !query.is_spectator && !query.is_invisible && !query.has_cape && query.armor_texture_slot(1) != 5"}});
    if(!Visuals::applyPack(game,folder,desc,effects))return false;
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
    QJsonObject header{{"name","Celestial Visuals"},{"description","Local visual modules and cape"},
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
    if (design<0 || design>6) return false;
    QSaveFile out(capeFile());
    const auto atlas=capeAtlas(design);
    if (!out.open(QIODevice::WriteOnly) || !out.putChar(char(design))
        || out.write(reinterpret_cast<const char*>(atlas.constBits()),atlas.sizeInBytes())!=atlas.sizeInBytes()) return false;
    const auto path=animationPath(design);
    if (!path.isEmpty()) {
        QImageReader reader(path);
        const int count=reader.imageCount();
        if (count<1 || count>157) return false;
        for (int i=0;i<count;++i) {
            const auto frame=reader.read();
            const int delay=reader.nextImageDelay();
            if (frame.isNull() || delay<1 || delay>255 || !out.putChar(char(delay))) return false;
            const QImage image=catFace(frame).convertToFormat(QImage::Format_RGBA8888);
            if (image.size()!=QSize(160,256) ||
                out.write(reinterpret_cast<const char*>(image.constBits()),image.sizeInBytes())!=image.sizeInBytes()) return false;
        }
    }
    if(!out.commit())return false;
    // A new server may load the pack again before the live renderer sees it.
    // Keep the fallback image current, including when the cape is removed.
    const auto base=QStandardPaths::writableLocation(QStandardPaths::GenericDataLocation)+"/mcpelauncher/games/com.mojang";
    const auto folder=Visuals::folder(base,"resource_packs","CelestialCapes",packId,false);
    if(!folder.isEmpty() && QFileInfo::exists(folder+"/manifest.json")){
        QSaveFile png(folder+"/textures/entity/celestial_live.png");
        if(!png.open(QIODevice::WriteOnly) || !atlas.save(&png,"PNG") || !png.commit())
            qWarning("Could not save cape for the next world load");
    }
    return true;
}

bool Backend::setCustomCrosshair(bool enabled) {
    const auto base=QStandardPaths::writableLocation(QStandardPaths::GenericDataLocation)+"/mcpelauncher/games/com.mojang";
    const auto folder=Visuals::folder(base,"resource_packs","CelestialCapes",packId,false);
    if(folder.isEmpty() || !QFileInfo::exists(folder+"/manifest.json"))return false;
    return Visuals::setCrosshair(folder,enabled);
}

bool Backend::applyCape(const QString &game, const QString &data, int design,const QJsonObject &effects) {
    if (design<0 || design>6) return false;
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
        const QString folder=Visuals::folder(base,"resource_packs","CelestialCapes",packId,true);
        if (folder.isEmpty() || !buildPack(game,folder,design,effects)) return false;
        packs.prepend(QJsonObject{{"pack_id",packId},{"version",QJsonArray{2,0,0}}});
    }
    return packs==original || (QDir().mkpath(base+"minecraftpe") && save(config.fileName(),QJsonDocument(packs)));
}

// While running, refresh only the existing, active pack. Never rewrite the game's
// global selection, other packs, options.txt or any world data here.
bool Backend::refreshVisualPack(const QString &game,const QString &data,int design,const QJsonObject &effects){
    const auto base=data+"/games/com.mojang";
    const auto folder=Visuals::folder(base,"resource_packs","CelestialCapes",packId,false);
    QFile config(base+"/minecraftpe/global_resource_packs.json");
    if(folder.isEmpty() || design<0 || design>6 || !config.open(QIODevice::ReadOnly))return false;
    const auto packs=QJsonDocument::fromJson(config.readAll()).array();
    for(const auto &pack:packs)
        if(pack.toObject()["pack_id"]==packId)return buildPack(game,folder,design,effects);
    return false;
}
