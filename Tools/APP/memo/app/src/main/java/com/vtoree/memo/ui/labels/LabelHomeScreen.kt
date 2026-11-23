package com.vtoree.memo.ui.labels

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.lazy.LazyRow
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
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
import androidx.compose.ui.draw.clip
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import com.vtoree.memo.data.LabelFieldDraft
import com.vtoree.memo.data.LabelListItem
import com.vtoree.memo.ui.MemoViewModel
import kotlinx.coroutines.launch

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun LabelHomeScreen(viewModel: MemoViewModel) {
    val labels by viewModel.labels.collectAsState()
    val query by viewModel.labelSearch.collectAsState()
    val isDescending by viewModel.labelDescending.collectAsState()
    var showEditor by remember { mutableStateOf(false) }
    var editingLabel by remember { mutableStateOf<LabelListItem?>(null) }
    var deletingLabel by remember { mutableStateOf<LabelListItem?>(null) }
    var deleteError by remember { mutableStateOf<String?>(null) }
    val scope = rememberCoroutineScope()

    Scaffold(
        topBar = {
            TopAppBar(
                title = { Text("내 라벨") },
                actions = {
                    Button(
                        onClick = {
                            editingLabel = null
                            showEditor = true
                        },
                        modifier = Modifier.padding(end = 12.dp),
                    ) {
                        Text("＋ 라벨 추가")
                    }
                },
            )
        },
    ) { contentPadding ->
        Column(
            modifier = Modifier
                .fillMaxSize()
                .padding(contentPadding)
                .padding(horizontal = 20.dp),
        ) {
            Text(
                text = "필요한 종류와 정보 항목을 직접 정리하세요.",
                style = MaterialTheme.typography.bodyMedium,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
                modifier = Modifier.padding(top = 8.dp, bottom = 14.dp),
            )
            OutlinedTextField(
                value = query,
                onValueChange = viewModel::setLabelSearch,
                modifier = Modifier.fillMaxWidth(),
                label = { Text("라벨 이름 검색") },
                singleLine = true,
            )
            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .padding(vertical = 8.dp),
                horizontalArrangement = Arrangement.End,
                verticalAlignment = Alignment.CenterVertically,
            ) {
                Text("이름 기준", style = MaterialTheme.typography.labelLarge)
                Spacer(Modifier.width(8.dp))
                OutlinedButton(onClick = viewModel::toggleLabelSort) {
                    Text(if (isDescending) "내림차순 ↓" else "오름차순 ↑")
                }
            }

            if (labels.isEmpty()) {
                Box(Modifier.fillMaxSize(), contentAlignment = Alignment.Center) {
                    Column(horizontalAlignment = Alignment.CenterHorizontally) {
                        Text(
                            text = if (query.isBlank()) "아직 만든 라벨이 없습니다." else "검색 결과가 없습니다.",
                            style = MaterialTheme.typography.titleMedium,
                            fontWeight = FontWeight.SemiBold,
                        )
                        Spacer(Modifier.height(8.dp))
                        Text(
                            text = if (query.isBlank()) "첫 라벨을 만들고 필요한 정보 항목을 추가해 보세요." else "다른 이름으로 검색하거나 검색어를 지워 보세요.",
                            color = MaterialTheme.colorScheme.onSurfaceVariant,
                        )
                        if (query.isBlank()) {
                            Spacer(Modifier.height(16.dp))
                            Button(onClick = {
                                editingLabel = null
                                showEditor = true
                            }) {
                                Text("첫 라벨 만들기")
                            }
                        }
                    }
                }
            } else {
                LazyColumn(
                    modifier = Modifier.fillMaxSize(),
                    verticalArrangement = Arrangement.spacedBy(12.dp),
                    contentPadding = androidx.compose.foundation.layout.PaddingValues(bottom = 24.dp),
                ) {
                    items(labels, key = { it.label.id }) { item ->
                        LabelCard(
                            item = item,
                            onOpen = { viewModel.openLabel(item.label.id, item.label.name) },
                            onEdit = {
                                editingLabel = item
                                showEditor = true
                            },
                            onDelete = {
                                deleteError = null
                                deletingLabel = item
                            },
                        )
                    }
                }
            }
        }
    }

    if (showEditor) {
        LabelEditorDialog(
            existing = editingLabel,
            onDismissRequest = { showEditor = false },
            onSave = viewModel::saveLabel,
        )
    }

    deletingLabel?.let { target ->
        AlertDialog(
            onDismissRequest = { deletingLabel = null; deleteError = null },
            title = { Text("라벨을 삭제할까요?") },
            text = {
                Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
                    Text(
                        "‘${target.label.name}’ 라벨과 카드 ${target.cardCount}개, 입력한 정보 값과 메모가 함께 삭제됩니다.",
                    )
                    deleteError?.let { Text(it, color = MaterialTheme.colorScheme.error) }
                }
            },
            confirmButton = {
                TextButton(
                    onClick = {
                        scope.launch {
                            try {
                                viewModel.deleteLabel(target.label.id)
                                deletingLabel = null
                                deleteError = null
                            } catch (failure: Exception) {
                                deleteError = failure.message ?: "라벨을 삭제하지 못했습니다."
                            }
                        }
                    },
                ) { Text("모두 삭제") }
            },
            dismissButton = {
                TextButton(onClick = { deletingLabel = null; deleteError = null }) { Text("취소") }
            },
        )
    }
}

@Composable
private fun LabelCard(
    item: LabelListItem,
    onOpen: () -> Unit,
    onEdit: () -> Unit,
    onDelete: () -> Unit,
) {
    val labelColor = labelColorFromHex(item.label.colorHex)
    Card(
        onClick = onOpen,
        modifier = Modifier.fillMaxWidth(),
        colors = CardDefaults.cardColors(containerColor = labelColor.copy(alpha = 0.58f)),
        border = androidx.compose.foundation.BorderStroke(1.dp, labelColor.copy(alpha = 0.9f)),
    ) {
        Column(Modifier.padding(18.dp)) {
            Text(item.label.name, style = MaterialTheme.typography.titleLarge, fontWeight = FontWeight.SemiBold)
            Spacer(Modifier.height(5.dp))
            Text(
                text = "카드 ${item.cardCount}개  ·  정보 ${item.fieldCount}개",
                style = MaterialTheme.typography.bodyMedium,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
            )
            Spacer(Modifier.height(7.dp))
            Text(
                text = item.fields.joinToString("  ·  ") { it.name }.ifBlank { "등록된 정보 항목 없음" },
                style = MaterialTheme.typography.bodySmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
                maxLines = 2,
            )
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.End,
            ) {
                TextButton(onClick = onEdit) { Text("수정") }
                TextButton(onClick = onDelete) { Text("삭제") }
            }
        }
    }
}

@Composable
private fun LabelEditorDialog(
    existing: LabelListItem?,
    onDismissRequest: () -> Unit,
    onSave: suspend (String?, String, List<LabelFieldDraft>, String) -> Unit,
) {
    val labelId = existing?.label?.id
    var labelName by remember(labelId) { mutableStateOf(existing?.label?.name.orEmpty()) }
    var colorHex by remember(labelId) {
        mutableStateOf(existing?.label?.colorHex ?: labelColorOptions.first().hex)
    }
    var fieldCountText by remember(labelId) { mutableStateOf(existing?.fieldCount?.toString() ?: "0") }
    var fields by remember(labelId) {
        mutableStateOf(existing?.fields?.map { EditableField(it.id, it.name) } ?: emptyList())
    }
    var error by remember(labelId) { mutableStateOf<String?>(null) }
    var confirmRemovedFields by remember(labelId) { mutableStateOf(false) }
    var saving by remember(labelId) { mutableStateOf(false) }
    val scope = rememberCoroutineScope()

    fun resizeFields(count: Int) {
        fields = when {
            count < fields.size -> fields.take(count)
            count > fields.size -> fields + List(count - fields.size) { EditableField(id = null, name = "") }
            else -> fields
        }
    }

    fun validate(): String? {
        val parsedCount = fieldCountText.toIntOrNull() ?: return "정보 항목 개수를 숫자로 입력해 주세요."
        if (parsedCount !in 0..30) return "정보 항목은 0개부터 30개까지 설정할 수 있습니다."
        if (parsedCount != fields.size) return "정보 항목 개수와 입력란 수를 맞춰 주세요."
        if (labelName.isBlank()) return "라벨 이름을 입력해 주세요."
        if (fields.any { it.name.isBlank() }) return "각 정보 항목의 이름을 입력해 주세요."
        return null
    }

    fun performSave() {
        val validationError = validate()
        if (validationError != null) {
            error = validationError
            return
        }
        scope.launch {
            saving = true
            error = null
            try {
                onSave(
                    labelId,
                    labelName,
                    fields.map { LabelFieldDraft(id = it.id, name = it.name) },
                    colorHex,
                )
                onDismissRequest()
            } catch (failure: Exception) {
                error = failure.message ?: "라벨을 저장하지 못했습니다."
            } finally {
                saving = false
                confirmRemovedFields = false
            }
        }
    }

    fun requestSave() {
        error = validate()
        if (error != null) return
        val savedIds = fields.mapNotNullTo(mutableSetOf()) { it.id }
        val removedCount = existing?.fields?.count { it.id !in savedIds } ?: 0
        if (removedCount > 0) confirmRemovedFields = true else performSave()
    }

    AlertDialog(
        onDismissRequest = onDismissRequest,
        title = { Text(if (existing == null) "라벨 추가" else "라벨 수정") },
        text = {
            Column(
                modifier = Modifier
                    .fillMaxWidth()
                    .heightIn(max = 520.dp)
                    .verticalScroll(rememberScrollState()),
                verticalArrangement = Arrangement.spacedBy(12.dp),
            ) {
                OutlinedTextField(
                    value = labelName,
                    onValueChange = { labelName = it; error = null },
                    modifier = Modifier.fillMaxWidth(),
                    label = { Text("라벨 이름") },
                    singleLine = true,
                )
                OutlinedTextField(
                    value = fieldCountText,
                    onValueChange = { input ->
                        fieldCountText = input.filter(Char::isDigit).take(2)
                        fieldCountText.toIntOrNull()?.takeIf { it in 0..30 }?.let(::resizeFields)
                        error = null
                    },
                    modifier = Modifier.fillMaxWidth(),
                    label = { Text("정보 항목 개수") },
                    supportingText = { Text("원하는 항목 수를 정하면 아래에 이름 입력란이 생깁니다. (최대 30개)") },
                    singleLine = true,
                    keyboardOptions = androidx.compose.foundation.text.KeyboardOptions(
                        keyboardType = androidx.compose.ui.text.input.KeyboardType.Number,
                    ),
                )
                Text("라벨 색상", style = MaterialTheme.typography.labelLarge)
                LazyRow(
                    modifier = Modifier.fillMaxWidth(),
                    horizontalArrangement = Arrangement.spacedBy(10.dp),
                    contentPadding = PaddingValues(horizontal = 2.dp),
                ) {
                    items(labelColorOptions, key = { it.hex }) { option ->
                        val selected = colorHex == option.hex
                        Box(
                            modifier = Modifier
                                .size(38.dp)
                                .clip(CircleShape)
                                .background(labelColorFromHex(option.hex))
                                .border(
                                    width = if (selected) 3.dp else 1.dp,
                                    color = if (selected) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.outlineVariant,
                                    shape = CircleShape,
                                )
                                .clickable { colorHex = option.hex }
                                .semantics { contentDescription = "${option.name} 색상" },
                            contentAlignment = Alignment.Center,
                        ) {
                            if (selected) Text("✓", style = MaterialTheme.typography.labelLarge)
                        }
                    }
                }
                Text(
                    "${labelColorOptions.firstOrNull { it.hex == colorHex }?.name ?: "선택한"} 색상 · 같은 라벨의 카드에 공통 적용",
                    style = MaterialTheme.typography.bodySmall,
                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                )
                fields.forEachIndexed { index, field ->
                    Row(
                        modifier = Modifier.fillMaxWidth(),
                        verticalAlignment = Alignment.CenterVertically,
                        horizontalArrangement = Arrangement.spacedBy(2.dp),
                    ) {
                        OutlinedTextField(
                            value = field.name,
                            onValueChange = { name ->
                                fields = fields.mapIndexed { current, old ->
                                    if (current == index) old.copy(name = name) else old
                                }
                                error = null
                            },
                            modifier = Modifier.weight(1f),
                            label = { Text("정보 항목 ${index + 1} 이름") },
                            singleLine = true,
                        )
                        TextButton(
                            enabled = index > 0,
                            contentPadding = PaddingValues(horizontal = 4.dp, vertical = 2.dp),
                            modifier = Modifier.semantics {
                                contentDescription = "정보 항목 ${index + 1} 위로 이동"
                            },
                            onClick = {
                                val next = fields.toMutableList()
                                val fieldToMove = next.removeAt(index)
                                next.add(index - 1, fieldToMove)
                                fields = next
                            },
                        ) { Text("위로") }
                        TextButton(
                            enabled = index < fields.lastIndex,
                            contentPadding = PaddingValues(horizontal = 4.dp, vertical = 2.dp),
                            modifier = Modifier.semantics {
                                contentDescription = "정보 항목 ${index + 1} 아래로 이동"
                            },
                            onClick = {
                                val next = fields.toMutableList()
                                val fieldToMove = next.removeAt(index)
                                next.add(index + 1, fieldToMove)
                                fields = next
                            },
                        ) { Text("아래로") }
                        TextButton(
                            contentPadding = PaddingValues(horizontal = 4.dp, vertical = 2.dp),
                            modifier = Modifier.semantics {
                                contentDescription = "정보 항목 ${index + 1} 삭제"
                            },
                            onClick = {
                                fields = fields.filterIndexed { current, _ -> current != index }
                                fieldCountText = fields.size.toString()
                                error = null
                            },
                        ) { Text("삭제", color = MaterialTheme.colorScheme.error) }
                    }
                }
                error?.let { Text(it, color = MaterialTheme.colorScheme.error) }
            }
        },
        confirmButton = {
            TextButton(enabled = !saving, onClick = ::requestSave) {
                Text(if (saving) "저장 중…" else "저장")
            }
        },
        dismissButton = {
            TextButton(enabled = !saving, onClick = onDismissRequest) { Text("취소") }
        },
    )

    if (confirmRemovedFields) {
        val removedFields = existing?.fields.orEmpty().filter { old -> fields.none { it.id == old.id } }
        AlertDialog(
            onDismissRequest = { confirmRemovedFields = false },
            title = { Text("정보 항목을 삭제할까요?") },
            text = {
                Text(
                    "${removedFields.joinToString("·") { it.name }} 항목이 삭제되고, 이 항목에 입력된 값이 라벨의 카드 ${existing?.cardCount ?: 0}개에서 모두 제거됩니다.",
                )
            },
            confirmButton = {
                TextButton(enabled = !saving, onClick = ::performSave) { Text("값까지 삭제하고 저장") }
            },
            dismissButton = {
                TextButton(onClick = { confirmRemovedFields = false }) { Text("취소") }
            },
        )
    }
}

private data class EditableField(val id: String?, val name: String)
