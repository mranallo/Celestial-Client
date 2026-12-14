#include "backend.h"
#include <QJsonArray>
#include <QJsonDocument>
#include <QJsonObject>
#include <QRegularExpression>
#include <QSaveFile>

namespace {
using Obj=QJsonObject;
using Arr=QJsonArray;

Obj pulse(const QString &ns, bool reverse) {
    const double dim=0.05, bright=1.0;
    return {{"anim_type","alpha"},{"duration",1.1},{"easing","linear"},
            {"from",reverse?bright:dim},{"to",reverse?dim:bright},
            {"next","@"+ns+(reverse?".celestial_light":".celestial_dark")}};
}

Obj chatUi(bool hud,const QString &filter) {
    const QString ns=hud?"hud":"chat";
    const QString row=hud?"chat_grid_item/chat_background":"messages_text";
    const QString text=hud?"chat_text":"text";
    Obj badge{{"type","label"},{"text","[CELESTIAL] "},{"localize",false},
              {"shadow",true},{"size",Arr{"default","default"}},{"layer",31},
              {"anchor_from","top_left"},{"anchor_to","top_left"},
              {"font_type","$chat_font_type"},{"font_scale_factor","$chat_font_scale_factor"},
              {"color",Arr{0.17,0.38,1.0}},
              {"bindings",Arr{Obj{{"binding_type","view"},{"source_control_name",text},{"resolve_sibling_scope",true},
                {"source_property_name",filter},{"target_property_name","#visible"}}}}};
    Obj highlight=badge;
    highlight.remove("bindings");
    highlight["color"]=Arr{0.34,0.85,1.0};
    highlight["alpha"]="@"+ns+".celestial_light";
    highlight["layer"]=1;
    badge["controls"]=Arr{Obj{{"celestial_glow",highlight}}};
    if(hud) badge["anims"]=Arr{"@hud.anim_chat_txt_wait"};
    Obj insert{{"array_name","controls"},{"operation","insert_front"},
               {"value",Arr{Obj{{"celestial_badge",badge}}}}};
    Obj doc{{"namespace",ns},{"celestial_light",pulse(ns,false)},{"celestial_dark",pulse(ns,true)}};
    if(hud) {
        // Keep Bedrock's background, lifetime, and original filtered message label.
        Obj message{{"size",Arr{"fill","default"}},{"anchor_from","top_left"},{"anchor_to","top_left"}};
        Obj line{{"type","stack_panel"},{"orientation","horizontal"},{"size",Arr{"100%-2px","100%cm"}},
                 {"anchor_from","top_left"},{"anchor_to","top_left"},{"offset",Arr{2,0}},
                 {"controls",Arr{Obj{{"celestial_badge",badge}},Obj{{"chat_text@hud.chat_label",message}}}}};
        doc[row]=Obj{{"controls",Arr{Obj{{"celestial_line",line}}}}};
    } else {
        doc[row]=Obj{{"size",Arr{"100%","100%cm"}},{"type","stack_panel"},{"orientation","horizontal"},{"modifications",Arr{insert}}};
        doc[row+"/text"]=Obj{{"size",Arr{"fill","default"}}};
    }
    return doc;
}
}

bool Backend::writeChatUi(const QString &folder,const QString &names) {
    QStringList matches;
    const QRegularExpression valid("^[\\p{L}\\p{N}_ .#-]{1,32}$");
    for (const QString &raw : names.split(',')) {
        const auto name=raw.trimmed();
        if (!valid.match(name).hasMatch()) continue;
        // Strip the opening delimiter before evaluating the sender prefix.
        matches << QString("(('%.%1s' * (#text - '<')) = '%2> ')").arg(name.size()+2).arg(name);
        matches << QString("(('%.%1s' * #text) = '%2: ')").arg(name.size()+2).arg(name);
    }
    const QDir ui(folder+"/ui");
    if (!ui.mkpath(".")) return false;
    // Retire the old English override without deleting unrelated translations.
    QFile lang(folder+"/texts/en_US.lang");
    if (lang.exists()) {
        if (!lang.open(QIODevice::ReadOnly)) return false;
        const bool generated = lang.readAll()=="chat.type.text=%s: %s\n";
        lang.close();
        if (generated && !lang.remove()) return false;
    }
    for (bool hud : {true,false}) {
        auto path=ui.filePath(hud?"hud_screen.json":"chat_screen.json");
        if (matches.isEmpty()) {
            if (QFile::exists(path) && !QFile::remove(path)) return false;
            continue;
        }
        QSaveFile file(path);
        const auto bytes=QJsonDocument(chatUi(hud,"("+matches.join(" or ")+")")).toJson();
        if (!file.open(QIODevice::WriteOnly) || file.write(bytes)!=bytes.size() || !file.commit()) return false;
    }
    return true;
}
