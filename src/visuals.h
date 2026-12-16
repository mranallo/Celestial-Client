#pragma once
#include <QJsonObject>
namespace Visuals {
QString folder(const QString &base,const QString &kind,const QString &name,const QString &uuid,bool migrate);
bool setCrosshair(const QString &folder,bool enabled);
bool prepareFire(const QString &game,const QString &base,bool low,const QString &file);
bool prepareGlint(const QString &game,const QString &base,int selection,const QString &file);
QJsonObject readGameJson(const QString &game,const QString &section,const QString &name);
bool applyPack(const QString &game,const QString &folder,QJsonObject &description,const QJsonObject &settings);
}
