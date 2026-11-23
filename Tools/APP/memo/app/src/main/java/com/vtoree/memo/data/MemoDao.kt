package com.vtoree.memo.data

import androidx.room.Dao
import androidx.room.Insert
import androidx.room.OnConflictStrategy
import androidx.room.Query
import androidx.room.Upsert
import kotlinx.coroutines.flow.Flow

@Dao
interface MemoDao {
    @Query("SELECT * FROM label_types ORDER BY name COLLATE NOCASE ASC, id ASC")
    fun observeLabels(): Flow<List<LabelTypeEntity>>

    @Query("SELECT * FROM label_fields ORDER BY labelId ASC, position ASC, id ASC")
    fun observeAllFields(): Flow<List<LabelFieldEntity>>

    @Query("SELECT * FROM data_cards")
    fun observeAllCards(): Flow<List<DataCardEntity>>

    @Query("SELECT * FROM label_types WHERE id = :labelId LIMIT 1")
    suspend fun getLabel(labelId: String): LabelTypeEntity?

    @Insert(onConflict = OnConflictStrategy.ABORT)
    suspend fun insertLabel(label: LabelTypeEntity)

    @Query("UPDATE label_types SET name = :name, colorHex = :colorHex WHERE id = :labelId")
    suspend fun updateLabel(labelId: String, name: String, colorHex: String)

    @Query("DELETE FROM label_types WHERE id = :labelId")
    suspend fun deleteLabel(labelId: String)

    @Query("SELECT * FROM label_fields WHERE labelId = :labelId ORDER BY position ASC, id ASC")
    fun observeFields(labelId: String): Flow<List<LabelFieldEntity>>

    @Query("SELECT * FROM label_fields WHERE labelId = :labelId ORDER BY position ASC, id ASC")
    suspend fun getFields(labelId: String): List<LabelFieldEntity>

    @Query("DELETE FROM label_fields WHERE labelId = :labelId")
    suspend fun deleteAllFields(labelId: String)

    @Query("DELETE FROM label_fields WHERE labelId = :labelId AND id NOT IN (:keptIds)")
    suspend fun deleteFieldsExcept(labelId: String, keptIds: List<String>)

    @Upsert
    suspend fun upsertFields(fields: List<LabelFieldEntity>)

    @Query("SELECT * FROM data_cards WHERE labelId = :labelId ORDER BY title COLLATE NOCASE ASC, id ASC")
    fun observeCards(labelId: String): Flow<List<DataCardEntity>>

    @Query("SELECT * FROM data_cards WHERE id = :cardId LIMIT 1")
    suspend fun getCard(cardId: String): DataCardEntity?

    @Insert(onConflict = OnConflictStrategy.ABORT)
    suspend fun insertCard(card: DataCardEntity)

    @Query(
        "UPDATE data_cards SET title = :title, updatedAt = :updatedAt " +
            "WHERE id = :cardId AND labelId = :labelId",
    )
    suspend fun updateCard(cardId: String, labelId: String, title: String, updatedAt: Long)

    @Query("DELETE FROM data_cards WHERE id = :cardId AND labelId = :labelId")
    suspend fun deleteCard(cardId: String, labelId: String)

    @Query(
        """
        SELECT field_values.* FROM field_values
        INNER JOIN data_cards ON data_cards.id = field_values.cardId
        WHERE data_cards.labelId = :labelId
        """,
    )
    fun observeValues(labelId: String): Flow<List<FieldValueEntity>>

    @Query("DELETE FROM field_values WHERE cardId = :cardId")
    suspend fun deleteValuesForCard(cardId: String)

    @Insert(onConflict = OnConflictStrategy.REPLACE)
    suspend fun insertValues(values: List<FieldValueEntity>)

    @Query(
        """
        SELECT detail_memos.* FROM detail_memos
        INNER JOIN data_cards ON data_cards.id = detail_memos.cardId
        WHERE data_cards.labelId = :labelId
        ORDER BY detail_memos.position ASC, detail_memos.createdAt ASC
        """,
    )
    fun observeMemos(labelId: String): Flow<List<DetailMemoEntity>>

    @Query("SELECT * FROM detail_memos WHERE id = :memoId LIMIT 1")
    suspend fun getMemo(memoId: String): DetailMemoEntity?

    @Query("SELECT COALESCE(MAX(position), -1) + 1 FROM detail_memos WHERE cardId = :cardId")
    suspend fun nextMemoPosition(cardId: String): Int

    @Insert(onConflict = OnConflictStrategy.ABORT)
    suspend fun insertMemo(memo: DetailMemoEntity)

    @Query(
        "UPDATE detail_memos SET title = :title, body = :body, updatedAt = :updatedAt " +
            "WHERE id = :memoId AND cardId = :cardId",
    )
    suspend fun updateMemo(memoId: String, cardId: String, title: String, body: String, updatedAt: Long)

    @Query("DELETE FROM detail_memos WHERE id = :memoId AND cardId = :cardId")
    suspend fun deleteMemo(memoId: String, cardId: String)
}
