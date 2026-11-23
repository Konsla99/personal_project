package com.vtoree.memo.ui.labels

import android.graphics.Color as AndroidColor
import androidx.compose.ui.graphics.Color
import com.vtoree.memo.data.DEFAULT_LABEL_COLOR_HEX

internal data class LabelColorOption(
    val name: String,
    val hex: String,
)

internal val labelColorOptions = listOf(
    LabelColorOption("세이지", DEFAULT_LABEL_COLOR_HEX),
    LabelColorOption("하늘", "#D8E7F4"),
    LabelColorOption("라벤더", "#E7DFF2"),
    LabelColorOption("샌드", "#F4E5BF"),
    LabelColorOption("피치", "#F4DCD5"),
    LabelColorOption("로즈", "#E8DCE4"),
    LabelColorOption("민트", "#D6E9E6"),
)

internal fun labelColorFromHex(hex: String): Color = Color(AndroidColor.parseColor(hex))
