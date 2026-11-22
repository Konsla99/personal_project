package com.vtoree.memo.data

import android.content.Context
import androidx.room.Database
import androidx.room.Room
import androidx.room.RoomDatabase

@Database(
    entities = [
        LabelTypeEntity::class,
        LabelFieldEntity::class,
        DataCardEntity::class,
        FieldValueEntity::class,
        DetailMemoEntity::class,
    ],
    version = 1,
    exportSchema = false,
)
abstract class MemoDatabase : RoomDatabase() {
    abstract fun memoDao(): MemoDao

    companion object {
        @Volatile
        private var instance: MemoDatabase? = null

        fun getInstance(context: Context): MemoDatabase =
            instance ?: synchronized(this) {
                instance ?: Room.databaseBuilder(
                    context.applicationContext,
                    MemoDatabase::class.java,
                    "label-memo.db",
                ).build().also { instance = it }
            }
    }
}
