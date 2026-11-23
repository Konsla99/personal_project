package com.vtoree.memo.data

import android.content.Context
import androidx.room.Database
import androidx.room.Room
import androidx.room.RoomDatabase
import androidx.room.migration.Migration
import androidx.sqlite.db.SupportSQLiteDatabase

@Database(
    entities = [
        LabelTypeEntity::class,
        LabelFieldEntity::class,
        DataCardEntity::class,
        FieldValueEntity::class,
        DetailMemoEntity::class,
    ],
    version = 2,
    exportSchema = false,
)
abstract class MemoDatabase : RoomDatabase() {
    abstract fun memoDao(): MemoDao

    companion object {
        private val MIGRATION_1_2 = object : Migration(1, 2) {
            override fun migrate(database: SupportSQLiteDatabase) {
                database.execSQL(
                    "ALTER TABLE label_types ADD COLUMN colorHex TEXT NOT NULL DEFAULT '$DEFAULT_LABEL_COLOR_HEX'",
                )
            }
        }

        @Volatile
        private var instance: MemoDatabase? = null

        fun getInstance(context: Context): MemoDatabase =
            instance ?: synchronized(this) {
                instance ?: Room.databaseBuilder(
                    context.applicationContext,
                    MemoDatabase::class.java,
                    "label-memo.db",
                ).addMigrations(MIGRATION_1_2).build().also { instance = it }
            }
    }
}
