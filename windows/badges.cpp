#include "backend.h"
#include <QCoreApplication>
int main(int argc, char **argv) {
    QCoreApplication app(argc,argv);
    return argc==3 && Backend::writeChatUi(argv[1],QString::fromUtf8(argv[2])) ? 0 : 1;
}
