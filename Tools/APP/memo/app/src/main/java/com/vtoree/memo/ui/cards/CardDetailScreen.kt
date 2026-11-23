package com.vtoree.memo.ui.cards

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.BoxWithConstraints
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.pager.HorizontalPager
import androidx.compose.foundation.pager.rememberPagerState
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.material3.TopAppBar
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.rememberUpdatedState
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.Alignment
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import com.vtoree.memo.data.DetailMemoEntity
import com.vtoree.memo.data.LabelFieldEntity
import com.vtoree.memo.ui.CardListEntry
import com.vtoree.memo.ui.labels.labelColorFromHex
import kotlinx.coroutines.flow.collect
import kotlinx.coroutines.flow.distinctUntilChanged
import kotlinx.coroutines.launch
import androidx.compose.runtime.snapshotFlow

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun CardDetailScreen(
    labelName: String,
    labelColorHex: String,
    selectedCardId: String,
    cards: List<CardListEntry>,
    fields: List<LabelFieldEntity>,
    onShowList: () -> Unit,
    onSelectCard: (String) -> Unit,
    onSaveCard: suspend (String?, String, Map<String, String>, String?, String) -> Unit,
    onDeleteCard: suspend (String) -> Unit,
    onSaveMemo: suspend (String?, String, String, String) -> Unit,
    onDeleteMemo: suspend (String, String) -> Unit,
) {
    val labelColor = labelColorFromHex(labelColorHex)
    val selectedIndex = cards.indexOfFirst { it.card.id == selectedCardId }
    if (selectedIndex < 0 || cards.isEmpty()) return

    val pagerState = rememberPagerState(initialPage = selectedIndex, pageCount = { cards.size })
    val currentEntry = cards.getOrNull(pagerState.currentPage) ?: cards[selectedIndex]
    val latestCards by rememberUpdatedState(cards)
    val latestSelectedCardId by rememberUpdatedState(selectedCardId)
    val latestOnSelectCard by rememberUpdatedState(onSelectCard)
    var editingCard by remember { mutableStateOf(false) }
    var deletingCard by remember { mutableStateOf(false) }
    var editingMemo by remember { mutableStateOf<DetailMemoEntity?>(null) }
    var addingMemo by remember { mutableStateOf(false) }
    var deletingMemo by remember { mutableStateOf<DetailMemoEntity?>(null) }
    var deleteError by remember { mutableStateOf<String?>(null) }
    val scope = rememberCoroutineScope()

    LaunchedEffect(selectedCardId, cards) {
        val page = cards.indexOfFirst { it.card.id == selectedCardId }
        if (page >= 0 && pagerState.currentPage != page) pagerState.scrollToPage(page)
    }
    LaunchedEffect(pagerState) {
        snapshotFlow { pagerState.currentPage }
            .distinctUntilChanged()
            .collect { page ->
                val currentSelectionIsVisible = latestCards.any { it.card.id == latestSelectedCardId }
                if (currentSelectionIsVisible) {
                    latestCards.getOrNull(page)?.card?.id?.let(latestOnSelectCard)
                }
            }
    }

    Scaffold(
        topBar = {
            TopAppBar(
                title = { Text("카드 상세 ${pagerState.currentPage + 1}/${cards.size}") },
                navigationIcon = {
                    OutlinedButton(
                        onClick = onShowList,
                        modifier = Modifier.padding(start = 8.dp),
                        contentPadding = PaddingValues(horizontal = 10.dp, vertical = 4.dp),
                    ) {
                        Text("← 카드 목록")
                    }
                },
                actions = {
                    TextButton(onClick = { editingCard = true }) { Text("수정") }
                    TextButton(onClick = { deleteError = null; deletingCard = true }) { Text("삭제") }
                },
            )
        },
    ) { padding ->
        HorizontalPager(
            state = pagerState,
            modifier = Modifier
                .fillMaxSize()
                .padding(padding),
            key = { page -> cards[page].card.id },
        ) { page ->
            val entry = cards[page]
            CardDetailPage(
                labelName = labelName,
                labelColor = labelColor,
                entry = entry,
                fields = fields,
                onEditMemo = { editingMemo = it },
                onAddMemo = { addingMemo = true },
                onDeleteMemo = { deletingMemo = it; deleteError = null },
            )
        }
    }

    if (editingCard) {
        CardEditorDialog(
            labelName = labelName,
            fields = fields,
            existing = currentEntry.card,
            initialValues = currentEntry.values,
            onDismissRequest = { editingCard = false },
            onSave = { cardId, title, values, memoTitle, memoBody ->
                onSaveCard(cardId, title, values, memoTitle, memoBody)
            },
        )
    }

    if (addingMemo || editingMemo != null) {
        val memo = editingMemo
        MemoEditorDialog(
            existing = memo,
            onDismissRequest = { addingMemo = false; editingMemo = null },
            onSave = { memoId, title, body ->
                onSaveMemo(memoId, currentEntry.card.id, title, body)
            },
        )
    }

    if (deletingCard) {
        AlertDialog(
            onDismissRequest = { deletingCard = false; deleteError = null },
            title = { Text("카드를 삭제할까요?") },
            text = {
                Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                    Text("‘${currentEntry.card.title}’ 카드의 정보 값 ${currentEntry.values.size}개와 메모 ${currentEntry.memos.size}개가 함께 삭제됩니다.")
                    deleteError?.let { Text(it, color = MaterialTheme.colorScheme.error) }
                }
            },
            confirmButton = {
                TextButton(
                    onClick = {
                        scope.launch {
                            try {
                                onDeleteCard(currentEntry.card.id)
                                deletingCard = false
                                onShowList()
                            } catch (failure: Exception) {
                                deleteError = failure.message ?: "카드를 삭제하지 못했습니다."
                            }
                        }
                    },
                ) { Text("모두 삭제") }
            },
            dismissButton = {
                TextButton(onClick = { deletingCard = false; deleteError = null }) { Text("취소") }
            },
        )
    }

    deletingMemo?.let { memo ->
        AlertDialog(
            onDismissRequest = { deletingMemo = null; deleteError = null },
            title = { Text("메모를 삭제할까요?") },
            text = {
                Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                    Text("‘${memo.title}’ 메모만 삭제됩니다.")
                    deleteError?.let { Text(it, color = MaterialTheme.colorScheme.error) }
                }
            },
            confirmButton = {
                TextButton(
                    onClick = {
                        scope.launch {
                            try {
                                onDeleteMemo(memo.cardId, memo.id)
                                deletingMemo = null
                                deleteError = null
                            } catch (failure: Exception) {
                                deleteError = failure.message ?: "메모를 삭제하지 못했습니다."
                            }
                        }
                    },
                ) { Text("삭제") }
            },
            dismissButton = {
                TextButton(onClick = { deletingMemo = null; deleteError = null }) { Text("취소") }
            },
        )
    }
}

@Composable
private fun CardDetailPage(
    labelName: String,
    labelColor: Color,
    entry: CardListEntry,
    fields: List<LabelFieldEntity>,
    onEditMemo: (DetailMemoEntity) -> Unit,
    onAddMemo: () -> Unit,
    onDeleteMemo: (DetailMemoEntity) -> Unit,
) {
    Column(
        modifier = Modifier
            .fillMaxSize()
            .verticalScroll(rememberScrollState())
            .padding(horizontal = 20.dp, vertical = 16.dp),
        verticalArrangement = Arrangement.spacedBy(16.dp),
    ) {
        Card(
            colors = CardDefaults.cardColors(containerColor = labelColor.copy(alpha = 0.58f)),
            border = androidx.compose.foundation.BorderStroke(1.dp, labelColor.copy(alpha = 0.9f)),
            shape = RoundedCornerShape(18.dp),
        ) {
            Column(Modifier.fillMaxWidth().padding(16.dp)) {
                Text(labelName, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary)
                Spacer(Modifier.height(3.dp))
                Text(entry.card.title, style = MaterialTheme.typography.headlineSmall, fontWeight = FontWeight.SemiBold)
            }
        }
        BoxWithConstraints(modifier = Modifier.fillMaxWidth()) {
            if (maxWidth >= 540.dp) {
                Row(
                    modifier = Modifier.fillMaxWidth(),
                    horizontalArrangement = Arrangement.spacedBy(16.dp),
                    verticalAlignment = Alignment.Top,
                ) {
                    CardInfoSection(
                        modifier = Modifier.weight(0.42f),
                        fields = fields,
                        values = entry.values,
                        labelColor = labelColor,
                    )
                    DetailMemoSection(
                        modifier = Modifier.weight(0.58f),
                        memos = entry.memos,
                        labelColor = labelColor,
                        onAddMemo = onAddMemo,
                        onEditMemo = onEditMemo,
                        onDeleteMemo = onDeleteMemo,
                    )
                }
            } else {
                Column(verticalArrangement = Arrangement.spacedBy(16.dp)) {
                    CardInfoSection(
                        modifier = Modifier.fillMaxWidth(),
                        fields = fields,
                        values = entry.values,
                        labelColor = labelColor,
                    )
                    DetailMemoSection(
                        modifier = Modifier.fillMaxWidth(),
                        memos = entry.memos,
                        labelColor = labelColor,
                        onAddMemo = onAddMemo,
                        onEditMemo = onEditMemo,
                        onDeleteMemo = onDeleteMemo,
                    )
                }
            }
        }
    }
}

@Composable
private fun CardInfoSection(
    modifier: Modifier,
    fields: List<LabelFieldEntity>,
    values: Map<String, String>,
    labelColor: Color,
) {
    Surface(
        modifier = modifier,
        shape = RoundedCornerShape(18.dp),
        color = labelColor.copy(alpha = 0.24f),
        border = androidx.compose.foundation.BorderStroke(1.dp, labelColor.copy(alpha = 0.58f)),
    ) {
        Column(
            modifier = Modifier.padding(16.dp),
            verticalArrangement = Arrangement.spacedBy(10.dp),
        ) {
            Text("등록 정보", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.SemiBold)
            if (fields.isEmpty()) {
                Text("이 라벨에는 추가 정보 항목이 없습니다.", color = MaterialTheme.colorScheme.onSurfaceVariant)
            } else {
                fields.forEachIndexed { index, field ->
                    Row(
                        modifier = Modifier.fillMaxWidth(),
                        verticalAlignment = Alignment.CenterVertically,
                    ) {
                        Surface(
                            modifier = Modifier.weight(0.38f),
                            shape = RoundedCornerShape(10.dp),
                            color = labelColor.copy(alpha = 0.44f),
                        ) {
                            Text(
                                field.name,
                                modifier = Modifier.padding(horizontal = 10.dp, vertical = 8.dp),
                                style = MaterialTheme.typography.labelLarge,
                                fontWeight = FontWeight.SemiBold,
                                maxLines = 1,
                                overflow = TextOverflow.Ellipsis,
                            )
                        }
                        Spacer(Modifier.width(12.dp))
                        Text(
                            values[field.id].orEmpty().ifBlank { "미입력" },
                            modifier = Modifier.weight(0.62f),
                            style = MaterialTheme.typography.bodyLarge,
                            color = MaterialTheme.colorScheme.onSurface,
                            fontWeight = FontWeight.Medium,
                        )
                    }
                    if (index < fields.lastIndex) {
                        HorizontalDivider(color = labelColor.copy(alpha = 0.36f))
                    }
                }
            }
        }
    }
}

@Composable
private fun DetailMemoSection(
    modifier: Modifier,
    memos: List<DetailMemoEntity>,
    labelColor: Color,
    onAddMemo: () -> Unit,
    onEditMemo: (DetailMemoEntity) -> Unit,
    onDeleteMemo: (DetailMemoEntity) -> Unit,
) {
    Surface(
        modifier = modifier,
        shape = RoundedCornerShape(18.dp),
        color = labelColor.copy(alpha = 0.24f),
        border = androidx.compose.foundation.BorderStroke(1.dp, labelColor.copy(alpha = 0.58f)),
    ) {
        Column(
            modifier = Modifier.padding(16.dp),
            verticalArrangement = Arrangement.spacedBy(10.dp),
        ) {
            Row(
                modifier = Modifier.fillMaxWidth(),
                verticalAlignment = Alignment.CenterVertically,
                horizontalArrangement = Arrangement.SpaceBetween,
            ) {
                Text("상세 메모 ${memos.size}개", style = MaterialTheme.typography.titleMedium, fontWeight = FontWeight.SemiBold)
                Button(onClick = onAddMemo) { Text("＋ 메모") }
            }
            if (memos.isEmpty()) {
                Text("등록된 메모가 없습니다.", color = MaterialTheme.colorScheme.onSurfaceVariant)
            } else {
                memos.forEachIndexed { index, memo ->
                    if (index > 0) HorizontalDivider(color = labelColor.copy(alpha = 0.36f))
                    Column(verticalArrangement = Arrangement.spacedBy(7.dp)) {
                        Row(
                            modifier = Modifier.fillMaxWidth(),
                            verticalAlignment = Alignment.CenterVertically,
                        ) {
                            Surface(
                                shape = RoundedCornerShape(9.dp),
                                color = labelColor.copy(alpha = 0.48f),
                            ) {
                                Text(
                                    "메모 ${index + 1}",
                                    modifier = Modifier.padding(horizontal = 9.dp, vertical = 6.dp),
                                    style = MaterialTheme.typography.labelMedium,
                                    fontWeight = FontWeight.SemiBold,
                                )
                            }
                            Spacer(Modifier.width(10.dp))
                            Text(
                                memo.title,
                                modifier = Modifier.weight(1f),
                                style = MaterialTheme.typography.titleMedium,
                                fontWeight = FontWeight.Bold,
                            )
                        }
                        Text(
                            memo.body.ifBlank { "내용 없음" },
                            modifier = Modifier.fillMaxWidth(),
                            style = MaterialTheme.typography.bodyLarge,
                            color = MaterialTheme.colorScheme.onSurface,
                        )
                        Row(
                            modifier = Modifier.fillMaxWidth(),
                            horizontalArrangement = Arrangement.End,
                        ) {
                            TextButton(onClick = { onEditMemo(memo) }) { Text("수정") }
                            TextButton(onClick = { onDeleteMemo(memo) }) { Text("삭제") }
                        }
                    }
                }
            }
        }
    }
}
