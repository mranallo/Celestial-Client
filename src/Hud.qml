import QtQuick

Item {
    id: hud
    property Item chatArea: null
    required property var settings
    property var track: null
    property real progress: 0
    required property var colors
    property bool editing: false
    property int selected: 0
    readonly property var positions: JSON.parse(settings.positions)
    readonly property var defaults: [60, 99, 205, 244, 283, 0, 0, 64, 103, 322, 142, 209]
    readonly property var widgets: [fps, movement, clicks, peak, clock, nowPlaying,
                                    crosshair, localClock, ram, modifiers, cpsGraph, fpsGraph]
    readonly property real selectedScale: positions[selected]?.zoom ?? 1

    function update(index, entry) {
        const next = Object.assign({}, positions)
        next[index] = entry
        settings.positions = JSON.stringify(next)
    }
    function zoomBy(step) {
        const zoom = Math.min(2.5, Math.max(0.5, Math.round((selectedScale + step)*10)/10))
        update(selected, Object.assign({}, positions[selected], {zoom: zoom}))
    }
    function clamp(v) { return Math.max(0, Math.min(1, v)) }
    component Tile: Rectangle {
        id: tile
        required property string label
        property int bit: 0
        height: 34; width: 172; radius: 5
        readonly property bool pressed: (backend.keys & bit) !== 0
        color: pressed ? hud.colors.accent : Qt.alpha(hud.colors.surface, 0.9)
        border.color: pressed ? hud.colors.light : hud.colors.accent
        Text {
            anchors.centerIn: parent; color: tile.pressed ? hud.colors.surface : hud.colors.light
            font.bold: true; font.pixelSize: 12; text: tile.label
        }
    }
    Repeater {
        model: hud.widgets.length
        delegate: Item {
            id: block
            required property int index
            objectName: "module" + index
            readonly property var entry: hud.positions[index] || ({})
            readonly property bool shown: !!(hud.settings.modules & (1 << index))
            readonly property bool chosen: hud.editing && hud.selected === index
            readonly property bool underChat: !!hud.chatArea && hud.chatArea.visible
                && x < hud.chatArea.x + hud.chatArea.width && y < hud.chatArea.y + hud.chatArea.height
                && x + width*scale > hud.chatArea.x && y + height*scale > hud.chatArea.y
            visible: hud.editing || (!underChat && shown && (index !== 5 || !!hud.track))
            opacity: shown ? 1 : 0.52
            z: chosen ? 1 : 0
            width: widget.width; height: widget.height
            transformOrigin: Item.TopLeft
            scale: entry.zoom ?? 1
            readonly property real dx: Math.max(0,hud.width-width*scale)
            readonly property real dy: Math.max(0,hud.height-height*scale)
            readonly property bool onRight: index === 5 || index === 7 || index === 8 || index >= 10
            x: Math.round(entry.x !== undefined ? entry.x*dx : index===6 ? dx/2 : onRight ? Math.max(0,dx-24) : Math.min(24,dx))
            y: Math.round(entry.y !== undefined ? entry.y*dy : index===6 ? dy/2 : index===5 ? Math.max(0,dy-24) : Math.min(hud.defaults[index],dy))
            Loader {
                id: widget
                sourceComponent: hud.widgets[block.index]
            }
            Rectangle {
                visible: hud.editing
                anchors.fill: parent; anchors.margins: -2
                radius: 6; color: "transparent"
                border.width: block.chosen ? 2 : 1
                border.color: block.chosen ? hud.colors.light : hud.colors.muted
            }
            MouseArea {
                id: drag
                anchors.fill: parent
                enabled: hud.editing
                cursorShape: pressed ? Qt.ClosedHandCursor : Qt.OpenHandCursor
                property point offset
                onPressed: mouse => {
                    hud.selected = block.index
                    offset = Qt.point(mouse.x*block.scale,mouse.y*block.scale)
                }
                onPositionChanged: mouse => {
                    if (!pressed) return
                    const p = mapToItem(hud,mouse.x,mouse.y)
                    hud.update(block.index, {
                        x: hud.clamp((p.x-offset.x)/Math.max(1,block.dx)),
                        y: hud.clamp((p.y-offset.y)/Math.max(1,block.dy)),
                        zoom: block.scale
                    })
                }
                onWheel: wheel => {
                    hud.selected = block.index
                    hud.zoomBy(wheel.angleDelta.y > 0 ? 0.1 : -0.1)
                }
            }
        }
    }
    Component {
        id: nowPlaying
        Rectangle {
            width: 278; height: 80; radius: 11
            color: Qt.alpha(hud.colors.surface, 0.95); border.color: hud.colors.accent
            Image {
                x: 10; y: 10; width: 60; height: 60
                source: hud.track?.cover ?? "qrc:/covers/alpha.jpg"
                fillMode: Image.PreserveAspectCrop
            }
            Text {
                x: 82; y: 10; text: "♫  NOW PLAYING"; font.bold: true
                font.pixelSize: 10; font.letterSpacing: 1.3; color: hud.colors.light
            }
            Text {
                x: 82; y: 29; width: 184; elide: Text.ElideRight
                text: hud.track?.title ?? "Sweden"; color: "#f4f8ff"; font.bold: true; font.pixelSize: 15
            }
            Text {
                x: 82; y: 48; width: 184; elide: Text.ElideRight
                text: hud.track?.artist ?? "C418"; color: hud.colors.muted; font.pixelSize: 13
            }
            Rectangle {
                x: 82; y: 69; width: 184; height: 3; radius: 2; color: hud.colors.line
                Rectangle { width: parent.width*hud.progress; height: 3; radius: 2; color: hud.colors.accent }
            }
        }
    }
    Component { id: fps; Tile { label: backend.fps < 0 ? "FPS" : backend.fps+" FPS" } }
    Component {
        id: movement
        Column {
            spacing: 5
            Tile { x: 59; width: 54; bit: 1; label: "W" }
            Row {
                spacing: 5
                Tile { width: 54; bit: 2; label: "A" }
                Tile { width: 54; bit: 4; label: "S" }
                Tile { width: 54; bit: 8; label: "D" }
            }
            Tile { height: 23; bit: 16; label: "──────" }
        }
    }
    Component {
        id: clicks
        Row {
            spacing: 4
            Tile { width: 84; bit: 32; label: "L   "+backend.left+" CPS" }
            Tile { width: 84; bit: 64; label: "R   "+backend.right+" CPS" }
        }
    }
    Component { id: peak; Tile { label: "PEAK    "+backend.peak+" CPS" } }
    Component {
        id: clock
        Tile { label: "SESSION    "+Math.floor(backend.seconds/60)+":"+String(backend.seconds%60).padStart(2,"0") }
    }
    Component {
        id: crosshair
        Crosshair {
            styleIndex: hud.settings.crosshairStyle
            ink: backend.keys & 96 ? hud.colors.light : hud.colors.accent
        }
    }
    Component {
        id: localClock
        Tile {
            id: timeTile
            label: ""
            Timer {
                interval: 1000; repeat: true; triggeredOnStart: true; running: timeTile.visible
                onTriggered: timeTile.label = "LOCAL    "+Qt.formatTime(new Date(),"HH:mm:ss")
            }
        }
    }
    Component {
        id: ram
        Tile {
            id: memory
            property int percent: -1
            label: "SYSTEM RAM    "+(percent < 0 ? "—" : percent+"%")
            Timer {
                interval: 1000; repeat: true; triggeredOnStart: true; running: memory.visible
                onTriggered: memory.percent = backend.memoryUsage()
            }
            Rectangle {
                x: 10; y: 27; width: 152; height: 2; color: hud.colors.line
                Rectangle { width: parent.width*Math.max(0,memory.percent)/100; height: 2; color: hud.colors.accent }
            }
        }
    }
    Component {
        id: modifiers
        Row {
            spacing: 4
            Tile { width: 84; bit: 128; label: "CTRL" }
            Tile { width: 84; bit: 256; label: "SHIFT" }
        }
    }
    component Graph: Rectangle {
        id: graph
        required property string title
        required property int reading
        property var samples: []
        readonly property int maximum: Math.max(1, ...samples)
        width: 172; height: 62; radius: 5
        color: Qt.alpha(hud.colors.surface, 0.9); border.color: hud.colors.accent
        onVisibleChanged: if (!visible) samples = []
        Timer {
            interval: 250; repeat: true; running: graph.visible && !hud.editing
            onTriggered: graph.samples = graph.samples.slice(-31).concat(graph.reading)
        }
        Text { x: 8; y: 6; text: graph.title; color: hud.colors.muted; font.bold: true; font.pixelSize: 11 }
        Text {
            anchors.right: parent.right; anchors.rightMargin: 8; y: 5
            text: graph.reading < 0 ? "—" : graph.reading
            color: hud.colors.light; font.bold: true; font.pixelSize: 13
        }
        Rectangle { x: 7; y: 54; width: 158; height: 1; color: hud.colors.line }
        Repeater {
            model: 32
            delegate: Rectangle {
                required property int index
                readonly property int value: graph.samples[graph.samples.length-32+index] ?? -1
                x: 7+index*5; y: 55-height; width: 3
                height: value < 0 ? 0 : Math.max(1,Math.round(30*value/graph.maximum))
                color: index === 31 ? hud.colors.light : hud.colors.accent
            }
        }
    }
    Component { id: cpsGraph; Graph { title: "LEFT CPS"; reading: backend.left } }
    Component { id: fpsGraph; Graph { title: "FPS"; reading: backend.fps } }
}
