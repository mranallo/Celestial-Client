import QtQuick

Window {
    id: menu
    objectName: "celestialMenu"
    required property var settings
    required property var names
    readonly property var track: music.track
    readonly property real progress: music.progress
    property int page: 0
    property bool closingKeyDown: false
    title: "Celestial Menu"
    transientParent: null
    flags: Qt.FramelessWindowHint | Qt.WindowStaysOnTopHint
    color: page === 2 ? "#59030912" : "#ac060910"
    width: Screen.width
    height: Screen.height
    Component.onCompleted: backend.configure(menu, true)
    function openMenu() {
        if (visible) return
        page = 0
        closingKeyDown = false
        show()
        surface.forceActiveFocus()
    }
    onVisibleChanged: if (!visible) settings.sync()
    // Keep the closing key inside the menu until release so Minecraft cannot
    // see the same press as another request to open the menu.
    Shortcut {
        sequence: "K"
        enabled: menu.visible && !music.searching
        autoRepeat: false
        onActivated: menu.closingKeyDown = true
    }
    Shortcut {
        sequence: "Left"
        enabled: menu.visible && !music.searching && music.current >= 0
        autoRepeat: false
        onActivated: music.skip(-1)
    }
    Shortcut {
        sequence: "Right"
        enabled: menu.visible && !music.searching && music.current >= 0
        autoRepeat: false
        onActivated: music.skip(1)
    }
    Shortcut {
        sequence: "Up"
        enabled: menu.visible && !music.searching && (menu.page === 4 || music.current >= 0)
        onActivated: music.adjustVolume(1)
    }
    Shortcut {
        sequence: "Down"
        enabled: menu.visible && !music.searching && (menu.page === 4 || music.current >= 0)
        onActivated: music.adjustVolume(-1)
    }
    component Label: Text {
        color: "#edf4ff"; font.pixelSize: 14; font.bold: true
    }
    component Button: Rectangle {
        id: button
        required property string caption
        signal clicked()
        width: 298; height: 48; radius: 9
        color: area.containsMouse ? "#245eb0" : "#141820"
        border.color: area.containsMouse ? "#519aff" : "#303d51"
        Label {
            anchors.verticalCenter: parent.verticalCenter
            anchors.horizontalCenter: parent.horizontalCenter
            text: button.caption; color: area.containsMouse ? "#ffffff" : "#e2e9f5"
        }
        MouseArea {
            id: area; anchors.fill: parent; hoverEnabled: true
            cursorShape: Qt.PointingHandCursor
            onClicked: button.clicked()
        }
    }
    Item {
        id: surface
        anchors.fill: parent
        focus: true
        Keys.onPressed: event => {
            if (event.isAutoRepeat) return
            if (event.key === Qt.Key_K && !music.searching) {
                menu.closingKeyDown = true
                event.accepted = true
            } else if (event.key === Qt.Key_Escape) {
                event.accepted = true
                if (menu.page !== 0) menu.page = 0
                else menu.hide()
            }
        }
        Keys.onReleased: event => {
            if (event.key === Qt.Key_K && !event.isAutoRepeat && menu.closingKeyDown) {
                event.accepted = true
                menu.hide()
            }
        }
        Rectangle {
            visible: menu.page === 0
            anchors.centerIn: parent
            id: home
            width: 350; height: 344
            anchors.horizontalCenterOffset: Math.max(0,300-parent.width/2)
            color: "#fa10141c"; radius: 18; border.color: "#36659f"
            Image { anchors.horizontalCenter: parent.horizontalCenter; y: 22; width: 34; height: 34; source: "qrc:/celestial.svg" }
            Label {
                anchors.horizontalCenter: parent.horizontalCenter; y: 64; font.pixelSize: 23
                text: "Celestial Menu"
            }
            Column {
                visible: menu.page === 0; x: 26; y: 111; spacing: 10
                Button { caption: "Modules"; onClicked: menu.page = 1 }
                Button { caption: "Layout"; onClicked: menu.page = 2 }
                Button { caption: "Cosmetics"; onClicked: menu.page = 3 }
            }
            Label {
                anchors.horizontalCenter: parent.horizontalCenter
                anchors.bottom: parent.bottom; anchors.bottomMargin: 22
                text: "K or Esc to close"
                color: "#93a5be"; font.pixelSize: 12; font.bold: false
            }
        }
        Item {
            visible: home.visible
            width: 104; height: 120
            anchors.right: home.left; anchors.rightMargin: 20
            anchors.verticalCenter: home.verticalCenter
            Column {
                anchors.centerIn: parent
                Label {
                    anchors.horizontalCenter: parent.horizontalCenter
                    text: "♫"; font.pixelSize: 68
                    color: musicHit.containsMouse ? "#519aff" : "#a7cdff"
                }
                Label { anchors.horizontalCenter: parent.horizontalCenter; text: "Music"; font.pixelSize: 17 }
            }
            MouseArea {
                id: musicHit; anchors.fill: parent; hoverEnabled: true
                cursorShape: Qt.PointingHandCursor
                onClicked: menu.page = 4
            }
        }
        Music {
            id: music; objectName: "musicPage"
            anchors.centerIn: parent; settings: menu.settings
            visible: menu.page === 4
            onBack: { menu.page = 0; surface.forceActiveFocus() }
        }
        Cosmetics {
            anchors.centerIn: parent; settings: menu.settings
            visible: menu.page === 3
            onBack: menu.page = 0
        }
        Modules {
            anchors.centerIn: parent
            visible: menu.page === 1
            settings: menu.settings
            names: menu.names
            onBack: menu.page = 0
            onEdit: moduleIndex => {
                if (moduleIndex >= 0) editor.selected = moduleIndex
                menu.page = 2
            }
        }
        Hud {
            id: editor; track: menu.track; progress: menu.progress; objectName: "editor"
            anchors.fill: parent; settings: menu.settings
            visible: menu.page === 2; editing: true
        }
        Rectangle {
            id: tools
            visible: menu.page === 2
            property bool topEdge: false
            anchors.horizontalCenter: parent.horizontalCenter
            y: topEdge ? 14 : parent.height-height-14
            width: 518; height: 92; radius: 12
            color: "#fa10141c"; border.color: "#36659f"
            MouseArea { anchors.fill: parent }
            Label {
                y: 12; anchors.horizontalCenter: parent.horizontalCenter
                text: "Drag to move   •   Scroll to resize   •   Dimmed modules are off"
                font.pixelSize: 12; color: "#a9bbd4"
            }
            Row {
                x: 12; y: 39; spacing: 6
                Button {
                    width: 148; height: 40; caption: menu.names[editor.selected] + "  ›"
                    onClicked: editor.selected = (editor.selected+1)%menu.names.length
                }
                Button { width: 36; height: 40; caption: "−"; onClicked: editor.zoomBy(-0.1) }
                Label { width: 50; height: 40; horizontalAlignment: Text.AlignHCenter; verticalAlignment: Text.AlignVCenter; text: Math.round(editor.selectedScale*100)+"%" }
                Button { width: 36; height: 40; caption: "+"; onClicked: editor.zoomBy(0.1) }
                Button { width: 62; height: 40; caption: "Reset"; onClicked: editor.update(editor.selected,{}) }
                Button { width: 40; height: 40; caption: tools.topEdge ? "↓" : "↑"; onClicked: tools.topEdge = !tools.topEdge }
                Button { width: 80; height: 40; caption: "Done"; onClicked: menu.page = 0 }
            }
        }
    }
}
