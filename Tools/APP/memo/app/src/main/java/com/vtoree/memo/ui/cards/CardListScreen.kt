package com.vtoree.memo.ui.cards

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.material3.TopAppBar
import androidx.compose.runtime.Composable
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import com.vtoree.memo.data.LabelFieldEntity
import com.vtoree.memo.ui.CardListEntry
import com.vtoree.memo.ui.MemoViewModel
import com.vtoree.memo.ui.labels.labelColorFromHex
import kotlinx.coroutines.launch

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun CardListScreen(viewModel: MemoViewModel) {
    val workspace by viewModel.workspace.collectAsState()
    val allLabels by viewModel.allLabels.collectAsState()
    val entries by viewModel.visibleCards.collectAsState()
    val query by viewModel.cardSearch.collectAsState()
    val labelId by viewModel.selectedLabelId.collectAsState()
    val currentWorkspace = workspace
    val label = allLabels.firstOrNull { it.label.id == labelId }?.label
    var showNewCard by remember { mutableStateOf(false) }
    var deleteTarget by remember { mutableStateOf<CardListEntry?>(null) }
    var deleteError by remember { mutableStateOf<String?>(null) }
    val scope = rememberCoroutineScope()

    Scaffold(
        topBar = {
            TopAppBar(
                title = { Text(label?.name ?: "라벨 카드") },
                navigationIcon = {
                    TextButton(onClick = viewModel::showLabelHome, modifier = Modifier.padding(start = 8.dp)) {
                        Text("← 라벨")
                    }
                },
                actions = {
                    Button(
                        onClick = { showNewCard = true },
                        modifier = Modifier.padding(end = 12.dp),
                    ) { Text("＋ 카드") }
                },
            )
        },
    ) { padding ->
        Column(
            modifier = Modifier
                .fillMaxSize()
                .padding(padding)
                .padding(horizontal = 20.dp),
        ) {
            Text(
                text = currentWorkspace?.fields?.joinToString("  ·  ") { it.name }
                    ?.ifBlank { "정보 항목 없이 카드 제목만 기록할 수 있습니다." }
                    ?: "라벨 정보를 불러오는 중입니다.",
                style = MaterialTheme.typography.bodySmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
                modifier = Modifier.padding(top = 8.dp, bottom = 12.dp),
            )
            OutlinedTextField(
                value = query,
                onValueChange = viewModel::setCardSearch,
                modifier = Modifier.fillMaxWidth(),
                label = { Text("카드·정보·메모 검색") },
                singleLine = true,
            )
            Text(
                text = "${entries.size}개 카드 · 제목 오름차순",
                style = MaterialTheme.typography.labelLarge,
                modifier = Modifier.padding(vertical = 10.dp),
            )

            if (currentWorkspace == null) {
                Column(Modifier.fillMaxSize(), horizontalAlignment = Alignment.CenterHorizontally) {
                    Text("라벨 카드를 불러오는 중입니다.", modifier = Modifier.padding(top = 40.dp))
                }
            } else if (entries.isEmpty()) {
                Column(
                    modifier = Modifier
                        .fillMaxSize()
                        .padding(top = 32.dp),
                    horizontalAlignment = Alignment.CenterHorizontally,
                    verticalArrangement = Arrangement.Top,
                ) {
                    Text(
                        if (query.isEmpty()) "아직 카드가 없습니다." else "검색 결과가 없습니다.",
                        style = MaterialTheme.typography.titleMedium,
                        fontWeight = FontWeight.SemiBold,
                    )
                    Spacer(Modifier.height(8.dp))
                    Text(
                        if (query.isEmpty()) "이 라벨에 첫 카드를 추가해 보세요." else "검색어를 바꾸거나 지워 보세요.",
                        color = MaterialTheme.colorScheme.onSurfaceVariant,
                    )
                    if (query.isEmpty()) {
                        Spacer(Modifier.height(14.dp))
                        Button(onClick = { showNewCard = true }) { Text("첫 카드 만들기") }
                    }
                }
            } else {
                LazyColumn(
                    modifier = Modifier.fillMaxSize(),
                    verticalArrangement = Arrangement.spacedBy(12.dp),
                    contentPadding = androidx.compose.foundation.layout.PaddingValues(bottom = 24.dp),
                ) {
                    items(entries, key = { it.card.id }) { entry ->
                        CardRow(
                            entry = entry,
                            fields = currentWorkspace.fields,
                            labelColorHex = label?.colorHex ?: com.vtoree.memo.data.DEFAULT_LABEL_COLOR_HEX,
                            onOpen = { viewModel.openCard(entry.card.id) },
                            onDelete = {
                                deleteError = null
                                deleteTarget = entry
                            },
                        )
                    }
                }
            }
        }
    }

    if (showNewCard && currentWorkspace != null) {
        CardEditorDialog(
            labelName = label?.name.orEmpty(),
            fields = currentWorkspace.fields,
            existing = null,
            initialValues = emptyMap(),
            onDismissRequest = { showNewCard = false },
            onSave = viewModel::saveCard,
        )
    }

    deleteTarget?.let { target ->
        AlertDialog(
            onDismissRequest = { deleteTarget = null; deleteError = null },
            title = { Text("카드를 삭제할까요?") },
            text = {
                Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                    Text("‘${target.card.title}’ 카드의 정보 값 ${target.values.size}개와 메모 ${target.memos.size}개가 함께 삭제됩니다.")
                    deleteError?.let { Text(it, color = MaterialTheme.colorScheme.error) }
                }
            },
            confirmButton = {
                TextButton(
                    onClick = {
                        scope.launch {
                            try {
                                viewModel.deleteCard(target.card.id)
                                deleteTarget = null
                                deleteError = null
                            } catch (failure: Exception) {
                                deleteError = failure.message ?: "카드를 삭제하지 못했습니다."
                            }
                        }
                    },
                ) { Text("모두 삭제") }
            },
            dismissButton = {
                TextButton(onClick = { deleteTarget = null; deleteError = null }) { Text("취소") }
            },
        )
    }
}

@Composable
private fun CardRow(
    entry: CardListEntry,
    fields: List<LabelFieldEntity>,
    labelColorHex: String,
    onOpen: () -> Unit,
    onDelete: () -> Unit,
) {
    val labelColor = labelColorFromHex(labelColorHex)
    Card(
        onClick = onOpen,
        modifier = Modifier.fillMaxWidth(),
        colors = CardDefaults.cardColors(containerColor = labelColor.copy(alpha = 0.58f)),
        border = androidx.compose.foundation.BorderStroke(1.dp, labelColor.copy(alpha = 0.9f)),
    ) {
        Column(Modifier.padding(18.dp)) {
            Text(entry.card.title, style = MaterialTheme.typography.titleLarge, fontWeight = FontWeight.SemiBold)
            Spacer(Modifier.height(10.dp))
            fields.take(3).forEach { field ->
                FieldValueTile(
                    name = field.name,
                    value = entry.values[field.id].orEmpty(),
                    labelColor = labelColor,
                    modifier = Modifier.padding(bottom = 6.dp),
                )
            }
            val latestMemo = entry.memos.maxByOrNull { it.updatedAt }
            if (latestMemo != null) {
                Spacer(Modifier.height(6.dp))
                Text(
                    "메모 · ${latestMemo.title}: ${latestMemo.body.lineSequence().firstOrNull().orEmpty()}",
                    style = MaterialTheme.typography.bodySmall,
                    color = MaterialTheme.colorScheme.primary,
                    maxLines = 1,
                )
            }
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.End,
                verticalAlignment = Alignment.CenterVertically,
            ) {
                Text("메모 ${entry.memos.size}개", style = MaterialTheme.typography.labelMedium)
                Spacer(Modifier.width(8.dp))
                TextButton(onClick = onDelete) { Text("삭제") }
            }
        }
    }
}
