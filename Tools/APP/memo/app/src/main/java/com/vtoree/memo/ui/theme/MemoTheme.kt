package com.vtoree.memo.ui.theme

import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.graphics.Color

private val LabelGreen = Color(0xFF28664E)
private val LabelGreenContainer = Color(0xFFD9EEE3)
private val Canvas = Color(0xFFF7F8F5)
private val Ink = Color(0xFF202925)

private val LightColors = lightColorScheme(
    primary = LabelGreen,
    onPrimary = Color.White,
    primaryContainer = LabelGreenContainer,
    onPrimaryContainer = Color(0xFF133D2B),
    secondary = Color(0xFF5D7669),
    background = Canvas,
    surface = Color.White,
    onSurface = Ink,
    onBackground = Ink,
    error = Color(0xFFB3261E),
)

@Composable
fun MemoTheme(content: @Composable () -> Unit) {
    MaterialTheme(
        colorScheme = LightColors,
        content = content,
    )
}
