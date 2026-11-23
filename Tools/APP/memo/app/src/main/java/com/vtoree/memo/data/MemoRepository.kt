package com.vtoree.memo.data

import androidx.room.withTransaction
import java.util.UUID
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.combine

class MemoRepository(private val database: MemoDatabase) {
    private val dao = database.memoDao()

    fun observeLabels(): Flow<List<LabelListItem>> =
        combine(dao.observeLabels(), dao.observeAllFields(), dao.observeAllCards()) { labels, fields, cards ->
            labels.map { label ->
                LabelListItem(
                    label = label,
                    fields = fields.filter { it.labelId == label.id },
                    cardCount = cards.count { it.labelId == label.id },
                )
            }
        }

    fun observeWorkspace(labelId: String): Flow<LabelWorkspace> =
        combine(
            dao.observeFields(labelId),
            dao.observeCards(labelId),
            dao.observeValues(labelId),
            dao.observeMemos(labelId),
        ) { fields, cards, values, memos ->
            LabelWorkspace(fields = fields, cards = cards, values = values, memos = memos)
        }

    suspend fun saveLabel(
        labelId: String?,
        name: String,
        fields: List<LabelFieldDraft>,
        colorHex: String = DEFAULT_LABEL_COLOR_HEX,
    ): String = database.withTransaction {
        val normalizedName = name.trim().requireNonBlank("라벨 이름")
        require(colorHex.isValidHexColor()) { "라벨 색상을 선택해 주세요." }
        val normalizedFields = fields.mapIndexed { index, field ->
            field.copy(name = field.name.trim().requireNonBlank("정보 이름")) to index
        }
        require(normalizedFields.mapNotNull { it.first.id }.distinct().size == normalizedFields.count { it.first.id != null }) {
            "같은 정보 항목을 중복해서 지정할 수 없습니다."
        }

        val id = labelId ?: UUID.randomUUID().toString()
        if (labelId == null) {
            dao.insertLabel(
                LabelTypeEntity(
                    id = id,
                    name = normalizedName,
                    createdAt = System.currentTimeMillis(),
                    colorHex = colorHex,
                ),
            )
        } else {
            checkNotNull(dao.getLabel(id)) { "라벨을 찾을 수 없습니다." }
            dao.updateLabel(id, normalizedName, colorHex)
        }

        val previousFields = if (labelId == null) emptyList() else dao.getFields(id)
        val previousIds = previousFields.mapTo(mutableSetOf()) { it.id }
        val requestedIds = normalizedFields.mapNotNullTo(mutableSetOf()) { it.first.id }
        require(requestedIds.all { it in previousIds }) { "다른 라벨의 정보 항목은 사용할 수 없습니다." }

        val savedFields = normalizedFields.map { (draft, position) ->
            LabelFieldEntity(
                id = draft.id ?: UUID.randomUUID().toString(),
                labelId = id,
                name = draft.name,
                position = position,
            )
        }

        if (labelId != null) {
            val savedIds = savedFields.map { it.id }
            if (savedIds.isEmpty()) dao.deleteAllFields(id) else dao.deleteFieldsExcept(id, savedIds)
        }
        if (savedFields.isNotEmpty()) dao.upsertFields(savedFields)
        id
    }

    suspend fun deleteLabel(labelId: String) {
        database.withTransaction { dao.deleteLabel(labelId) }
    }

    suspend fun saveCard(
        cardId: String?,
        labelId: String,
        title: String,
        values: Map<String, String>,
        initialMemoTitle: String? = null,
        initialMemoBody: String = "",
    ): String = database.withTransaction {
        val normalizedTitle = title.trim().requireNonBlank("카드 제목")
        val normalizedMemoTitle = initialMemoTitle?.trim()?.takeIf { it.isNotEmpty() }
        val hasInitialMemo = normalizedMemoTitle != null || initialMemoBody.isNotBlank()
        require(!hasInitialMemo || normalizedMemoTitle != null) { "메모 내용을 입력하려면 메모 제목을 입력해 주세요." }
        checkNotNull(dao.getLabel(labelId)) { "라벨을 찾을 수 없습니다." }
        val fields = dao.getFields(labelId)
        require(values.keys.all { key -> fields.any { it.id == key } }) { "현재 라벨에 없는 정보 항목이 포함되어 있습니다." }

        val now = System.currentTimeMillis()
        val id = cardId ?: UUID.randomUUID().toString()
        if (cardId == null) {
            dao.insertCard(
                DataCardEntity(
                    id = id,
                    labelId = labelId,
                    title = normalizedTitle,
                    createdAt = now,
                    updatedAt = now,
                ),
            )
        } else {
            val existing = checkNotNull(dao.getCard(id)) { "카드를 찾을 수 없습니다." }
            require(existing.labelId == labelId) { "다른 라벨의 카드는 수정할 수 없습니다." }
            dao.updateCard(id, labelId, normalizedTitle, now)
        }

        dao.deleteValuesForCard(id)
        val savedValues = fields.map { field ->
            FieldValueEntity(cardId = id, fieldId = field.id, value = values[field.id].orEmpty())
        }
        if (savedValues.isNotEmpty()) dao.insertValues(savedValues)
        if (cardId == null && normalizedMemoTitle != null) {
            dao.insertMemo(
                DetailMemoEntity(
                    id = UUID.randomUUID().toString(),
                    cardId = id,
                    title = normalizedMemoTitle,
                    body = initialMemoBody,
                    position = dao.nextMemoPosition(id),
                    createdAt = now,
                    updatedAt = now,
                ),
            )
        }
        id
    }

    suspend fun deleteCard(labelId: String, cardId: String) {
        database.withTransaction { dao.deleteCard(cardId, labelId) }
    }

    suspend fun saveMemo(
        memoId: String?,
        cardId: String,
        title: String,
        body: String,
    ): String = database.withTransaction {
        val normalizedTitle = title.trim().requireNonBlank("메모 제목")
        checkNotNull(dao.getCard(cardId)) { "카드를 찾을 수 없습니다." }
        val now = System.currentTimeMillis()
        val id = memoId ?: UUID.randomUUID().toString()
        if (memoId == null) {
            dao.insertMemo(
                DetailMemoEntity(
                    id = id,
                    cardId = cardId,
                    title = normalizedTitle,
                    body = body,
                    position = dao.nextMemoPosition(cardId),
                    createdAt = now,
                    updatedAt = now,
                ),
            )
        } else {
            val existing = checkNotNull(dao.getMemo(id)) { "메모를 찾을 수 없습니다." }
            require(existing.cardId == cardId) { "다른 카드의 메모는 수정할 수 없습니다." }
            dao.updateMemo(id, cardId, normalizedTitle, body, now)
        }
        id
    }

    suspend fun deleteMemo(cardId: String, memoId: String) {
        database.withTransaction { dao.deleteMemo(memoId, cardId) }
    }
}

private fun String.requireNonBlank(fieldName: String): String {
    require(isNotBlank()) { "${fieldName}을 입력해 주세요." }
    return this
}

private fun String.isValidHexColor(): Boolean =
    length == 7 && first() == '#' && drop(1).all { it in '0'..'9' || it.lowercaseChar() in 'a'..'f' }
