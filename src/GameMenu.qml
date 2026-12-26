import QtQuick

Window {
    id: menu
    objectName: "celestialMenu"
    required property var themes
    required property var colors
    required property var settings
    required property var names
    readonly property var track: music.track
    readonly property real progress: music.progress
    signal prankDismissed()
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
        property bool navigation: false
        signal clicked()
        width: 298; height: 48; radius: 9
        color: area.containsMouse ? menu.colors.hover : menu.colors.button
        border.color: area.containsMouse ? menu.colors.accent : menu.colors.line
        Behavior on color { ColorAnimation { duration: 95 } }
        Glyph {
            visible: button.navigation; x: 17; y: 14; name: button.caption
            ink: area.containsMouse ? "#ffffff" : menu.colors.accent
        }
        Glyph {
            visible: button.navigation; name: "Next"; y: 14
            x: button.width-(area.containsMouse ? 31 : 36)
            ink: area.containsMouse ? "#ffffff" : menu.colors.muted
            Behavior on x { NumberAnimation { duration: 120; easing.type: Easing.OutQuad } }
        }
        Label {
            anchors.verticalCenter: parent.verticalCenter
            x: button.navigation ? 53 : (button.width-width)/2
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
                if (menu.page >= 7) menu.hide()
                else if (menu.page === 5 || menu.page === 6) menu.page = 1
                else if (menu.page !== 0) menu.page = 0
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
            anchors.verticalCenterOffset: -33
            color: menu.colors.surface; radius: 18; border.color: menu.colors.border
            Canvas {
                width: parent.width; height: 66
                property color accent: menu.colors.accent
                onAccentChanged: requestPaint()
                onPaint: {
                    const c=getContext("2d")
                    c.clearRect(0,0,width,height)
                    c.strokeStyle=accent; c.fillStyle=accent
                    c.save(); c.translate(175,38); c.rotate(-0.28)
                    c.globalAlpha=0.52; c.lineWidth=1
                    c.beginPath(); c.ellipse(-39,-10,78,20); c.stroke()
                    c.globalAlpha=1; c.beginPath(); c.arc(38,2,2.4,0,2*Math.PI); c.fill()
                    c.restore()
                    for (const stars of [[[20,49],[47,28],[78,38],[92,20],[123,33]],
                                         [[230,42],[251,29],[278,38],[307,16],[333,33]]]) {
                        c.globalAlpha=0.32; c.beginPath()
                        for (const [x,y] of stars) c.lineTo(x,y)
                        c.stroke()
                        for (const [x,y] of stars) {
                            c.globalAlpha=0.9; c.beginPath(); c.arc(x,y,1.7,0,2*Math.PI); c.fill()
                        }
                    }
                    c.globalAlpha=1
                }
            }
            Image { anchors.horizontalCenter: parent.horizontalCenter; y: 21; width: 34; height: 34; source: menu.colors.logo || "qrc:/celestial.svg" }
            Label {
                anchors.horizontalCenter: parent.horizontalCenter; y: 64; font.pixelSize: 23
                text: "Celestial Menu"
            }
            Column {
                visible: menu.page === 0; x: 26; y: 111; spacing: 10
                Button { navigation: true; caption: "Modules"; onClicked: menu.page = 1 }
                Button { navigation: true; caption: "Layout"; onClicked: menu.page = 2 }
                Button { navigation: true; caption: "Cosmetics"; onClicked: menu.page = 3 }
            }
            Label {
                anchors.horizontalCenter: parent.horizontalCenter
                anchors.bottom: parent.bottom; anchors.bottomMargin: 22
                text: "K or Esc to close"
                color: menu.colors.muted; font.pixelSize: 12; font.bold: false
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
                    color: musicHit.containsMouse ? menu.colors.accent : menu.colors.light
                }
                Label { anchors.horizontalCenter: parent.horizontalCenter; text: "Music"; font.pixelSize: 17 }
            }
            MouseArea {
                id: musicHit; anchors.fill: parent; hoverEnabled: true
                cursorShape: Qt.PointingHandCursor
                onClicked: menu.page = 4
            }
        }
        Rectangle {
            id: picker
            objectName: "themePicker"
            visible: menu.page === 0 || menu.page === 1
            anchors.top: menu.page === 0 ? home.bottom : modules.bottom
            anchors.horizontalCenter: menu.page === 0 ? home.horizontalCenter : modules.horizontalCenter
            anchors.topMargin: 10
            width: 350; height: 56; radius: 14
            color: menu.colors.surface; border.color: menu.colors.border
            property string preview: ""
            onVisibleChanged: preview = ""
            Label {
                x: 18; y: 10; text: "COLOR THEME"; font.pixelSize: 10
                font.letterSpacing: 1.2; color: menu.colors.muted
            }
            Label { x: 18; y: 25; text: picker.preview || menu.colors.name; color: menu.colors.light }
            Row {
                x: 122; anchors.verticalCenter: parent.verticalCenter
                Repeater {
                    model: menu.themes
                    delegate: Item {
                        id: swatch
                        required property var modelData
                        readonly property bool chosen: menu.colors.name === modelData.name
                        width: 36; height: 40
                        function choose() {
                            menu.settings.menuTheme = modelData.name
                            menu.settings.sync()
                        }
                        Accessible.role: Accessible.RadioButton
                        Accessible.name: modelData.name
                        Accessible.checked: chosen
                        Accessible.onPressAction: choose()
                        Rectangle {
                            anchors.centerIn: parent; width: 30; height: 30; radius: 15
                            color: "transparent"; border.width: 2
                            border.color: swatch.chosen ? swatch.modelData.accent : hit.containsMouse ? "#ffffff" : "transparent"
                            Rectangle {
                                anchors.centerIn: parent; width: 20; height: 20; radius: 10
                                color: swatch.modelData.accent
                                Rectangle {
                                    visible: swatch.chosen
                                    anchors.centerIn: parent; width: 7; height: 7; radius: 4
                                    color: swatch.modelData.surface
                                }
                            }
                        }
                        MouseArea {
                            id: hit; anchors.fill: parent; hoverEnabled: true; cursorShape: Qt.PointingHandCursor
                            onEntered: picker.preview=swatch.modelData.name
                            onExited: picker.preview=""
                            onClicked: swatch.choose()
                        }
                    }
                }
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
        Effects {
            colors: menu.colors
            anchors.centerIn: parent; settings: menu.settings
            visible: menu.page === 5
            onBack: menu.page = 1
        }
        Rectangle {
            visible: menu.page >= 6
            anchors.centerIn: parent
            width: 440; height: 244; radius: 16
            color: menu.colors.surface; border.color: menu.colors.border
            Label {
                objectName: "hackTitle"
                anchors.horizontalCenter: parent.horizontalCenter; y: 24
                text: menu.page === 6 ? "Hack Mode" : "Bro Really Thought"
                font.pixelSize: menu.page === 6 ? 22 : 32
            }
            Label {
                visible: menu.page === 6
                anchors.centerIn: parent; anchors.verticalCenterOffset: -16
                horizontalAlignment: Text.AlignHCenter
                text: "This enables the hack modules section,\nAre you sure you want to continue"
                font.pixelSize: 16
            }
            Row {
                visible: menu.page === 6
                x: 20; y: 176; spacing: 12
                Button { width: 194; caption: "No do not continue"; onClicked: menu.page = 1 }
                Button { width: 194; caption: "yes continue"; onClicked: menu.page = 7 }
            }
            Text {
                objectName: "prankFaces"
                visible: menu.page === 7
                anchors.horizontalCenter: parent.horizontalCenter
                y: 88; height: 64; verticalAlignment: Text.AlignVCenter
                text: "🤣  🤣  🤣"; font.pixelSize: 46; color: "white"
                SequentialAnimation on y {
                    running: menu.visible && menu.page === 7
                    loops: Animation.Infinite
                    NumberAnimation { from: 88; to: 68; duration: 500; easing.type: Easing.InOutSine }
                    NumberAnimation { from: 68; to: 88; duration: 500; easing.type: Easing.InOutSine }
                }
            }
            Button {
                visible: menu.page === 7
                anchors.horizontalCenter: parent.horizontalCenter; y: 176; width: 180
                caption: "Dismiss"
                onClicked: { menu.hide(); menu.prankDismissed() }
            }
        }
        Modules {
            onHackPrompt: menu.page = 6
            id: modules
            colors: menu.colors
            anchors.verticalCenterOffset: -33
            onVisuals: menu.page = 5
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
            id: editor; colors: menu.colors; track: menu.track; progress: menu.progress; objectName: "editor"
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
            color: menu.colors.surface; border.color: menu.colors.border
            MouseArea { anchors.fill: parent }
            Label {
                y: 12; anchors.horizontalCenter: parent.horizontalCenter
                text: "Drag to move   •   Scroll to resize   •   Dimmed modules are off"
                font.pixelSize: 12; color: menu.colors.muted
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
