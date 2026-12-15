// Reuse Celestial's original atlas generator. No game data is packaged.
#include "../src/capes.cpp"
#include <QCoreApplication>
int main(int argc,char **argv){
    QCoreApplication app(argc,argv);
    QImage banner(464,155,QImage::Format_RGB32);
    { QPainter painter(&banner);painter.setRenderHint(QPainter::Antialiasing);drawBanner(painter); }
    if(!banner.save(QString("%1/banner.png").arg(argv[1])))return 1;
    for(int i : {1,2,4,6})
        if(!capeAtlas(i).save(QString("%1/%2.png").arg(argv[1]).arg(i)))return 1;
}
