import QtQuick

Rectangle {
    id: panel
    required property var colors
    required property var settings
    signal back()
    property int group: 0
    readonly property var modules: backend.visualModules()
    readonly property var values: JSON.parse(settings.effects || "{}")
    readonly property string advice: "Click a setting to cycle through its choices. Changes save automatically."
    property string hint: advice
    property string feedback: ""
    width: 446; height: 494; radius: 16
    color: panel.colors.surface; border.color: panel.colors.border
    onVisibleChanged: if (!visible) result.stop(); else if (visible) { group=0; hint=advice; feedback="" }
    function change(module) {
        const next = Object.assign({}, values)
        const value = ((next[module.id] || 0)+1)%module.choices.length
        if (value) next[module.id]=value
        else delete next[module.id]
        settings.effects=JSON.stringify(next)
        settings.sync()
        hint=module.hint
        result.stop()
        feedback=backend.updateVisual(module.id,settings.effects,settings.cape)
        if(!feedback){
            feedback="Waiting for Bedrock to render the new textures…"
            result.effect=module.id
            result.choice=value
            result.attempt=0
            result.start()
        }
    }
    Timer {
        id: result
        property string effect
        property int choice
        property int attempt
        interval: 200; repeat: true
        onTriggered: {
            const message=backend.textureFeedback(effect,choice)
            if(!message && ++attempt<30)return
            panel.feedback=message || "Saved."
            stop()
        }
    }
    MouseArea { anchors.fill: parent }
    component Caption: Text {
        font.pixelSize: 14; font.bold: true; color: "#eef4ff"
        anchors.verticalCenter: parent.verticalCenter
    }
    component Action: Rectangle {
        id: action
        required property string label
        property bool chosen: false
        signal clicked()
        radius: 7; height: 34
        color: hover.containsMouse ? panel.colors.hover : chosen ? panel.colors.selected : panel.colors.button
        border.color: chosen ? panel.colors.accent : panel.colors.line
        Caption { text: action.label; anchors.horizontalCenter: parent.horizontalCenter }
        MouseArea {
            id: hover; anchors.fill: parent; hoverEnabled: true
            cursorShape: Qt.PointingHandCursor
            onClicked: action.clicked()
        }
    }
    Text { x: 18; y: 18; text: "Visual modules"; font.pixelSize: 20; font.bold: true; color: "#edf4ff" }
    Action { x: 349; y: 13; width: 79; label: "Back"; onClicked: panel.back() }
    Row {
        x: 18; y: 59; spacing: 8
        Action { width: 201; label: "Appearance"; chosen: panel.group===0; onClicked: { result.stop(); panel.group=0; panel.hint=panel.advice; panel.feedback="" } }
        Action { width: 201; label: "Camera"; chosen: panel.group===1; onClicked: { result.stop(); panel.group=1; panel.hint=panel.advice; panel.feedback="" } }
    }
    Column {
        x: 18; y: 104; spacing: 4
        Repeater {
            model: panel.modules
            delegate: Rectangle {
                id: row
                required property var modelData
                readonly property int value: panel.values[modelData.id] || 0
                objectName: "effect_"+modelData.id
                visible: panel.group===modelData.group
                width: 410; height: 39; radius: 6
                color: hit.containsMouse ? panel.colors.hover : value ? panel.colors.selected : panel.colors.button
                Caption { x: 13; text: row.modelData.name; font.bold: false }
                Rectangle {
                    visible: row.value>0 && (row.modelData.id==="glint" || row.modelData.id==="hurt")
                    anchors.verticalCenter: parent.verticalCenter; x: 316
                    width: 10; height: 10; radius: 5
                    color: ["transparent","#77cfff","#b380ff","#ffc45b","#ff678c","#45efb4"][row.value] || "transparent"
                }
                Caption {
                    anchors.right: parent.right; anchors.rightMargin: 14
                    text: row.modelData.choices[row.value]; font.pixelSize: 13
                    color: hit.containsMouse ? "#ffffff" : row.value ? panel.colors.light : panel.colors.muted
                }
                MouseArea {
                    id: hit; anchors.fill: parent; hoverEnabled: true; cursorShape: Qt.PointingHandCursor
                    onEntered: panel.hint=row.modelData.hint
                    onClicked: panel.change(row.modelData)
                }
            }
        }
    }
    Text {
        x: 20; y: 414; width: 406; font.pixelSize: 12; color: "#bdc9db"
        wrapMode: Text.WordWrap; text: panel.hint
    }
    Text {
        x: 20; y: 455; width: 406; height: 32; wrapMode: Text.WordWrap
        font.pixelSize: 12; font.bold: true; color: panel.colors.light
        text: panel.feedback
    }
}
