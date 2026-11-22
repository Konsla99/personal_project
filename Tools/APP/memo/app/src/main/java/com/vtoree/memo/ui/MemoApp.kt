package com.vtoree.memo.ui

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.Button
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Text
import androidx.compose.material3.TopAppBar
import androidx.compose.runtime.Composable
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import com.vtoree.memo.ui.labels.LabelHomeScreen

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun MemoApp(viewModel: MemoViewModel) {
    val selectedLabelId by viewModel.selectedLabelId.collectAsState()
    val labels by viewModel.labels.collectAsState()

    if (selectedLabelId == null) {
        LabelHomeScreen(viewModel)
    } else {
        val selectedLabel = labels.firstOrNull { it.label.id == selectedLabelId }
        Scaffold(
            topBar = {
                TopAppBar(
                    title = { Text(selectedLabel?.label?.name ?: "라벨") },
                    navigationIcon = {
                        Button(
                            onClick = viewModel::showLabelHome,
                            modifier = Modifier.padding(start = 12.dp),
                        ) {
                            Text("← 라벨")
                        }
                    },
                )
            },
        ) { padding ->
            Column(
                modifier = Modifier
                    .fillMaxSize()
                    .padding(padding),
                horizontalAlignment = Alignment.CenterHorizontally,
                verticalArrangement = Arrangement.Center,
            ) {
                Text("‘${selectedLabel?.label?.name.orEmpty()}’ 라벨의 카드", style = MaterialTheme.typography.titleLarge)
                Text(
                    "라벨별 카드 관리를 이어서 구성하고 있습니다.",
                    modifier = Modifier.padding(top = 8.dp),
                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                )
            }
        }
    }
}
