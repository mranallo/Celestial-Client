import QtQuick

Rectangle {
    id: picker
    required property var settings
    required property var colors
    width: 100; height: 30; radius: 5
    color: hot.containsMouse ? colors.hover : colors.surface
    border.color: colors.line
    Crosshair {
        id: preview
        x: -1; y: -1; scale: 0.75
        styleIndex: picker.settings.crosshairStyle
        ink: picker.colors.accent
    }
    Text {
        x: 31; anchors.verticalCenter: parent.verticalCenter
        text: preview.style.name; color: picker.colors.light; font.bold: true; font.pixelSize: 12
    }
    Text { x: 84; anchors.verticalCenter: parent.verticalCenter; text: "›"; font.pixelSize: 18; color: picker.colors.muted }
    MouseArea {
        id: hot; anchors.fill: parent; hoverEnabled: true; cursorShape: Qt.PointingHandCursor
        onClicked: picker.settings.crosshairStyle = (picker.settings.crosshairStyle+1)%backend.crosshairs.length
    }
}
