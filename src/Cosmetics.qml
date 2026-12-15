import QtQuick

Rectangle {
    id: panel
    required property var settings
    signal back()
    property bool error: false
    function choose(design) {
        error = !backend.selectCape(design)
        if (!error) {
            settings.cape = design
            settings.sync()
        }
    }
    width: 472; height: 552
    radius: 16; color: "#10141c"; border.color: "#36659f"
    component Caption: Text {
        color: "#edf4ff"; font.pixelSize: 14; font.bold: true
        anchors.horizontalCenter: parent.horizontalCenter
    }
    Caption { y: 16; text: "Cosmetics"; font.pixelSize: 23 }
    Caption { y: 46; text: "CAPES   /   LOCAL THIRD PERSON"; font.pixelSize: 11; font.letterSpacing: 1.4; color: "#89baff" }
    Item {
        y: 76; width: parent.width; height: 360
        Repeater {
            model: ["Celestial Logo","Launcher Banner","Happy Cat","Solar","Pop Cat","Button"]
            delegate: Rectangle {
                id: card
                required property int index
                required property string modelData
                readonly property bool chosen: panel.settings.cape === index+1
                readonly property string animation: index === 2 ? "qrc:/happy-cat.gif" : index === 4 ? "qrc:/pop-cat.gif" : ""
                x: 18 + 148*(index%3)
                y: index < 3 ? 0 : 184
                width: 140; height: 176; radius: 10
                color: hit.containsMouse ? "#204579" : chosen ? "#172d4a" : "#171e2a"
                border.color: chosen || hit.containsMouse ? "#549fff" : "#30435f"
                Image {
                    anchors.horizontalCenter: parent.horizontalCenter
                    y: 10; width: 72; height: 115
                    source: card.animation ? "" : backend.capePreview(card.index+1)
                }
                AnimatedImage {
                    anchors.horizontalCenter: parent.horizontalCenter
                    y: 10; width: 72; height: 115
                    source: card.animation
                    fillMode: Image.PreserveAspectCrop
                    clip: true
                    playing: visible && !!card.animation && panel.Window.window.visible
                }
                Caption { y: 131; font.pixelSize: 13; text: card.modelData }
                Caption { y: 151; font.pixelSize: 11; text: card.chosen ? "✓  SELECTED" : "SELECT"; color: "#8ec3ff" }
                MouseArea {
                    id: hit; anchors.fill: parent; hoverEnabled: true; cursorShape: Qt.PointingHandCursor
                    onClicked: panel.choose(card.index+1)
                }
            }
        }
    }
    Caption { y: 445; text: "Unequip official capes and elytra to see your selection."; font.pixelSize: 12; color: "#b2bfd2"; font.bold: false }
    Caption { y: 465; text: panel.error ? "Could not update cape" : "Changes apply live in games launched with Celestial."; font.pixelSize: 12; color: "#8ec3ff" }
    Row {
        y: 492; anchors.horizontalCenter: parent.horizontalCenter; spacing: 14
        Repeater {
            model: ["Remove cape", "Done"]
            delegate: Rectangle {
                required property int index
                required property string modelData
                width: 174; height: 40; radius: 8
                color: action.containsMouse ? "#245eb0" : "#141820"
                border.color: action.containsMouse ? "#519aff" : "#303d51"
                Caption { anchors.verticalCenter: parent.verticalCenter; text: parent.index === 0 && !panel.settings.cape ? "✓  No cape" : parent.modelData }
                MouseArea {
                    id: action; anchors.fill: parent; hoverEnabled: true; cursorShape: Qt.PointingHandCursor
                    onClicked: {
                        if (parent.index === 0) panel.choose(0)
                        else panel.back()
                    }
                }
            }
        }
    }
}
