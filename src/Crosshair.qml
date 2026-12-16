import QtQuick

Item {
    id: mark
    required property int styleIndex
    required property color ink
    readonly property var style: backend.crosshairs[styleIndex] || backend.crosshairs[0]
    width: 32; height: 32
    // Outline the whole shape first so joined strokes have no interior seams.
    Repeater {
        model: 2
        delegate: Item {
            required property int index
            readonly property int pad: index === 0 ? 1 : 0
            anchors.fill: parent
            Repeater {
                model: mark.style.bars
                delegate: Rectangle {
                    required property var modelData
                    x: modelData[0]-parent.pad; y: modelData[1]-parent.pad
                    width: modelData[2]+2*parent.pad; height: modelData[3]+2*parent.pad
                    color: parent.pad ? "#080b10" : mark.ink
                }
            }
        }
    }
}
