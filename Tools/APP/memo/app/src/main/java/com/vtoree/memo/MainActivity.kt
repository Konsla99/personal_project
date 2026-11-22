package com.vtoree.memo

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.ui.Modifier
import androidx.compose.runtime.remember
import androidx.lifecycle.viewmodel.compose.viewModel
import com.vtoree.memo.data.MemoDatabase
import com.vtoree.memo.data.MemoRepository
import com.vtoree.memo.ui.MemoApp
import com.vtoree.memo.ui.MemoViewModel
import com.vtoree.memo.ui.MemoViewModelFactory
import com.vtoree.memo.ui.theme.MemoTheme

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        setContent {
            MemoTheme {
                val repository = remember {
                    MemoRepository(MemoDatabase.getInstance(applicationContext))
                }
                val viewModel: MemoViewModel = viewModel(
                    factory = remember(repository) { MemoViewModelFactory(repository) },
                )
                Surface(
                    modifier = Modifier.fillMaxSize(),
                    color = MaterialTheme.colorScheme.background,
                ) {
                    MemoApp(viewModel)
                }
            }
        }
    }
}
