// Reuse Celestial's original atlas generator. No game data is packaged.
#include "../src/capes.cpp"
#include <QCoreApplication>
int main(int argc,char **argv){
    QCoreApplication app(argc,argv);
    for(int i=1;i<=3;i++)
        if(!capeAtlas(i).save(QString("%1/%2.png").arg(argv[1]).arg(i)))return 1;
}
