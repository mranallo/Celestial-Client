import QtQuick

Item {
    id: hud
    required property var settings
    property var track: null
    property real progress: 0
    required property var colors
    property bool editing: false
    property int selected: 0
    readonly property var positions: JSON.parse(settings.positions)
    readonly property var defaults: [60, 99, 205, 244, 283]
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
        model: 6
        delegate: Item {
            id: block
            required property int index
            objectName: "module" + index
            readonly property var entry: hud.positions[index] || ({})
            readonly property bool shown: !!(hud.settings.modules & (1 << index))
            readonly property bool chosen: hud.editing && hud.selected === index
            visible: hud.editing || (shown && (index !== 5 || !!hud.track))
            opacity: shown ? 1 : 0.52
            z: chosen ? 1 : 0
            width: index === 5 ? 278 : 172; height: index === 5 ? 80 : index === 1 ? 101 : 34
            transformOrigin: Item.TopLeft
            scale: entry.zoom ?? 1
            readonly property real dx: Math.max(0,hud.width-width*scale)
            readonly property real dy: Math.max(0,hud.height-height*scale)
            x: Math.round(entry.x === undefined ? (index===5 ? Math.max(0,dx-24) : Math.min(24,dx)) : entry.x*dx)
            y: Math.round(entry.y === undefined ? (index===5 ? Math.max(0,dy-24) : Math.min(hud.defaults[index],dy)) : entry.y*dy)
            Loader {
                sourceComponent: [fps, movement, clicks, peak, clock, nowPlaying][block.index]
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
}
