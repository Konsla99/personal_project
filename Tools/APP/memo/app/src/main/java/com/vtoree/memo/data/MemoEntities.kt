package com.vtoree.memo.data

import androidx.room.Entity
import androidx.room.ColumnInfo
import androidx.room.ForeignKey
import androidx.room.Index
import androidx.room.PrimaryKey

@Entity(tableName = "label_types")
data class LabelTypeEntity(
    @PrimaryKey val id: String,
    val name: String,
    val createdAt: Long,
    @ColumnInfo(defaultValue = "'$DEFAULT_LABEL_COLOR_HEX'")
    val colorHex: String = DEFAULT_LABEL_COLOR_HEX,
)

const val DEFAULT_LABEL_COLOR_HEX = "#DCE8E0"

@Entity(
    tableName = "label_fields",
    foreignKeys = [
        ForeignKey(
            entity = LabelTypeEntity::class,
            parentColumns = ["id"],
            childColumns = ["labelId"],
            onDelete = ForeignKey.CASCADE,
        ),
    ],
    indices = [Index("labelId")],
)
data class LabelFieldEntity(
    @PrimaryKey val id: String,
    val labelId: String,
    val name: String,
    val position: Int,
)

@Entity(
    tableName = "data_cards",
    foreignKeys = [
        ForeignKey(
            entity = LabelTypeEntity::class,
            parentColumns = ["id"],
            childColumns = ["labelId"],
            onDelete = ForeignKey.CASCADE,
        ),
    ],
    indices = [Index("labelId")],
)
data class DataCardEntity(
    @PrimaryKey val id: String,
    val labelId: String,
    val title: String,
    val createdAt: Long,
    val updatedAt: Long,
)

@Entity(
    tableName = "field_values",
    primaryKeys = ["cardId", "fieldId"],
    foreignKeys = [
        ForeignKey(
            entity = DataCardEntity::class,
            parentColumns = ["id"],
            childColumns = ["cardId"],
            onDelete = ForeignKey.CASCADE,
        ),
        ForeignKey(
            entity = LabelFieldEntity::class,
            parentColumns = ["id"],
            childColumns = ["fieldId"],
            onDelete = ForeignKey.CASCADE,
        ),
    ],
    indices = [Index("fieldId")],
)
data class FieldValueEntity(
    val cardId: String,
    val fieldId: String,
    val value: String,
)

@Entity(
    tableName = "detail_memos",
    foreignKeys = [
        ForeignKey(
            entity = DataCardEntity::class,
            parentColumns = ["id"],
            childColumns = ["cardId"],
            onDelete = ForeignKey.CASCADE,
        ),
    ],
    indices = [Index("cardId")],
)
data class DetailMemoEntity(
    @PrimaryKey val id: String,
    val cardId: String,
    val title: String,
    val body: String,
    val position: Int,
    val createdAt: Long,
    val updatedAt: Long,
)

data class LabelListItem(
    val label: LabelTypeEntity,
    val fields: List<LabelFieldEntity>,
    val cardCount: Int,
) {
    val fieldCount: Int get() = fields.size
}

data class LabelWorkspace(
    val fields: List<LabelFieldEntity>,
    val cards: List<DataCardEntity>,
    val values: List<FieldValueEntity>,
    val memos: List<DetailMemoEntity>,
)

data class LabelFieldDraft(
    val id: String? = null,
    val name: String,
)
