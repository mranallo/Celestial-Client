import QtQuick

Item {
    id: root
    required property var colors
    required property var settings
    required property var names
    signal back()
    signal visuals()
    signal hackPrompt()
    signal edit(int moduleIndex)
    property int category: 0
    readonly property var groups: ["HUD modules", "Performance", "Input", "Session"]
    readonly property var categories: [1,2,2,2,3,3,2,3,1,2,2,1]
    property int first: 0
    onCategoryChanged: first = 0
    readonly property int activeCount: names.filter((_,i) => settings.modules & (1 << i)).length
    width: 498; height: 344
    onVisibleChanged: if (visible) { category = 0; first = 0 }

    component Caption: Text {
        font.pixelSize: 14
        color: "#bfc3cc"
        anchors.verticalCenter: parent.verticalCenter
    }
    component Panel: Rectangle {
        radius: 6; color: root.colors.button; border.color: root.colors.border
        Rectangle {
            anchors.fill: parent; anchors.margins: -3
            color: "transparent"; radius: 9; border.width: 3; border.color: "#23000000"
        }
    }
    component Icon: Canvas {
        id: icon
        required property int kind
        property color ink: "#aeb4bf"
        width: 18; height: 18
        anchors.verticalCenter: parent.verticalCenter
        onInkChanged: requestPaint()
        onKindChanged: requestPaint()
        onPaint: {
            let c = getContext("2d")
            c.clearRect(0,0,18,18)
            c.strokeStyle = ink
            c.lineWidth = 1.5
            c.lineCap = "round"
            c.lineJoin = "round"
            c.beginPath()
            if (kind === 0) {
                for (let x of [2,10]) for (let y of [2,10]) c.rect(x,y,5.5,5.5)
            } else if (kind === 1) {
                c.moveTo(1,10); c.lineTo(5,10); c.lineTo(8,3); c.lineTo(11,15); c.lineTo(13,9); c.lineTo(17,9)
            } else if (kind === 2) {
                c.rect(1,4,16,10)
                for (let x of [4,7,10,13]) { c.moveTo(x,7); c.lineTo(x+0.5,7) }
                c.moveTo(6,11); c.lineTo(12,11)
            } else if (kind === 3) {
                c.arc(9,9,7,0,Math.PI*2); c.moveTo(9,5); c.lineTo(9,9); c.lineTo(12,11)
            } else if (kind === 4) {
                c.rect(2,2,14,14); c.moveTo(7,2); c.lineTo(7,16); c.moveTo(7,8); c.lineTo(16,8)
            } else {
                c.moveTo(8,3); c.lineTo(2,9); c.lineTo(8,15); c.moveTo(2,9); c.lineTo(16,9)
            }
            c.stroke()
        }
    }
    component Entry: Rectangle {
        id: entry
        required property string title
        property bool selected: false
        property int symbol: -1
        property bool options: false
        property bool arrow: false
        signal clicked()
        signal configure()
        width: parent.width; height: 42
        color: hot.containsMouse || dots.containsMouse ? root.colors.hover : selected ? root.colors.selected : "transparent"
        readonly property color ink: hot.containsMouse || dots.containsMouse ? "#ffffff" : selected ? root.colors.light : "#c1c6cf"
        Icon { x: 15; visible: entry.symbol >= 0; kind: entry.symbol; ink: entry.ink }
        Caption { x: entry.symbol >= 0 ? 45 : 16; text: entry.title; color: entry.ink }
        Caption { visible: entry.arrow; anchors.right: parent.right; anchors.rightMargin: 16; text: "›"; font.pixelSize: 19; color: entry.ink }
        MouseArea {
            id: hot; anchors.fill: parent; anchors.rightMargin: entry.options ? 40 : 0
            hoverEnabled: true; cursorShape: Qt.PointingHandCursor
            onClicked: entry.clicked()
        }
        MouseArea {
            id: dots; visible: entry.options; width: 40; height: parent.height; anchors.right: parent.right
            hoverEnabled: true; cursorShape: Qt.PointingHandCursor
            onClicked: entry.configure()
            Column {
                anchors.centerIn: parent; spacing: 3
                Repeater { model: 3; Rectangle { width: 3; height: 3; radius: 2; color: entry.ink } }
            }
        }
    }
    Panel {
        width: 224; height: root.height
        Column {
            x: 1; y: 1; width: parent.width-2
            Rectangle {
                width: parent.width; height: 48; color: root.colors.surface; radius: 5
                Image { x: 15; anchors.verticalCenter: parent.verticalCenter; width: 23; height: 23; source: root.colors.logo || "qrc:/celestial.svg" }
                Caption { x: 47; text: "CELESTIAL"; font.bold: true; font.letterSpacing: 1.2; color: "#f2f5fa" }
                Caption { x: 157; text: "HUD"; color: root.colors.accent; font.pixelSize: 10; font.bold: true }
            }
            Repeater {
                model: root.groups
                delegate: Entry {
                    required property int index
                    required property string modelData
                    title: modelData; symbol: index; arrow: true
                    selected: root.category === index
                    onClicked: root.category = index
                }
            }
            Row {
                width: parent.width
                Entry { width: 124; title: "Edit layout"; onClicked: root.edit(-1) }
                Entry { width: 98; title: "Reset all"; onClicked: root.settings.positions="{}" }
            }
            Entry { title: "Visuals  /  Camera"; symbol: 4; arrow: true; onClicked: root.visuals() }
            Row {
                Entry { width: 92; title: "Back"; symbol: 5; onClicked: root.back() }
                Entry { width: 130; title: "Hack Mode"; arrow: true; onClicked: root.hackPrompt() }
            }
        }
    }
    Panel {
        x: 238; width: 260; height: rows.height+2
        Column {
            id: rows
            x: 1; y: 1; width: parent.width-2
            Rectangle {
                width: parent.width; height: 48; color: root.colors.surface; radius: 5
                Icon { x: 15; kind: root.category; ink: "#e3e8f0" }
                Caption { x: 45; text: root.groups[root.category]; color: "#edf2fa"; font.bold: true }
                Caption { anchors.right: parent.right; anchors.rightMargin: 16; text: "MODULES"; font.pixelSize: 10; color: root.colors.muted; font.letterSpacing: 1 }
            }
            Repeater {
                model: root.names
                delegate: Entry {
                    required property int index
                    required property string modelData
                    title: modelData; options: true
                    visible: root.category === 0 ? index >= root.first && index < root.first+6
                                                 : root.categories[index] === root.category
                    selected: !!(root.settings.modules & (1 << index))
                    onClicked: root.settings.toggleModule(index)
                    Loader {
                        active: parent.index === 6; x: 116; y: 6
                        sourceComponent: CrosshairPicker { settings: root.settings; colors: root.colors }
                    }
                    onConfigure: root.edit(index)
                    Rectangle { width: 3; height: 20; radius: 1; anchors.verticalCenter: parent.verticalCenter; visible: parent.selected; color: root.colors.accent }
                }
            }
            Rectangle {
                width: parent.width; height: 38; color: root.colors.surface; radius: 5
                Caption { x: 16; text: root.activeCount + " of " + root.names.length + " active"; font.pixelSize: 12; color: root.colors.muted }
                Caption { visible: root.category !== 0; anchors.right: parent.right; anchors.rightMargin: 16; text: "Auto-saved"; font.pixelSize: 12; color: root.colors.muted }
                Rectangle {
                    visible: root.category === 0
                    anchors.right: parent.right; anchors.rightMargin: 6; y: 4
                    width: 108; height: 30; radius: 5
                    color: pager.containsMouse ? root.colors.hover : root.colors.selected
                    Caption { anchors.horizontalCenter: parent.horizontalCenter; text: root.first ? "‹  Previous" : "Next  ›"; color: root.colors.light; font.pixelSize: 13 }
                    MouseArea {
                        id: pager; anchors.fill: parent; hoverEnabled: true; cursorShape: Qt.PointingHandCursor
                        onClicked: root.first = root.first ? 0 : 6
                    }
                }
            }
        }
    }
}
