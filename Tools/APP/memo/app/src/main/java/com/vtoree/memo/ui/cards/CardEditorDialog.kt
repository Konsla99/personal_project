package com.vtoree.memo.ui.cards

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import com.vtoree.memo.data.DataCardEntity
import com.vtoree.memo.data.LabelFieldEntity
import kotlinx.coroutines.launch

@Composable
fun CardEditorDialog(
    labelName: String,
    fields: List<LabelFieldEntity>,
    existing: DataCardEntity?,
    initialValues: Map<String, String>,
    onDismissRequest: () -> Unit,
    onSave: suspend (String?, String, Map<String, String>, String?, String) -> Unit,
) {
    var title by remember(existing?.id) { mutableStateOf(existing?.title.orEmpty()) }
    var values by remember(existing?.id) { mutableStateOf(initialValues.toMap()) }
    var memoTitle by remember(existing?.id) { mutableStateOf("") }
    var memoBody by remember(existing?.id) { mutableStateOf("") }
    var error by remember(existing?.id) { mutableStateOf<String?>(null) }
    var saving by remember(existing?.id) { mutableStateOf(false) }
    val scope = rememberCoroutineScope()

    AlertDialog(
        onDismissRequest = onDismissRequest,
        title = { Text(if (existing == null) "카드 추가" else "카드 수정") },
        text = {
            Column(
                modifier = Modifier
                    .fillMaxWidth()
                    .heightIn(max = 520.dp)
                    .verticalScroll(rememberScrollState()),
                verticalArrangement = Arrangement.spacedBy(12.dp),
            ) {
                Text(labelName, style = MaterialTheme.typography.labelLarge, color = MaterialTheme.colorScheme.primary)
                OutlinedTextField(
                    value = title,
                    onValueChange = { title = it; error = null },
                    modifier = Modifier.fillMaxWidth(),
                    label = { Text("카드 제목") },
                    supportingText = { Text("예: 이름, 업체명, 물품명") },
                    singleLine = true,
                )
                fields.forEach { field ->
                    OutlinedTextField(
                        value = values[field.id].orEmpty(),
                        onValueChange = { value -> values = values + (field.id to value) },
                        modifier = Modifier.fillMaxWidth(),
                        label = { Text(field.name) },
                        minLines = 1,
                    )
                }
                if (fields.isEmpty()) {
                    Text(
                        "이 라벨에는 등록된 정보 항목이 없습니다. 카드 제목만 저장할 수 있습니다.",
                        color = MaterialTheme.colorScheme.onSurfaceVariant,
                    )
                }
                if (existing == null) {
                    Text("상세 메모 (선택)", style = MaterialTheme.typography.titleSmall)
                    OutlinedTextField(
                        value = memoTitle,
                        onValueChange = { memoTitle = it; error = null },
                        modifier = Modifier.fillMaxWidth(),
                        label = { Text("메모 제목") },
                        singleLine = true,
                    )
                    OutlinedTextField(
                        value = memoBody,
                        onValueChange = { memoBody = it; error = null },
                        modifier = Modifier.fillMaxWidth(),
                        label = { Text("메모 내용") },
                        minLines = 3,
                    )
                }
                error?.let { Text(it, color = MaterialTheme.colorScheme.error) }
            }
        },
        confirmButton = {
            TextButton(
                enabled = !saving,
                onClick = {
                    if (title.isBlank()) {
                        error = "카드 제목을 입력해 주세요."
                    } else if ((memoTitle.isNotBlank() || memoBody.isNotBlank()) && memoTitle.isBlank()) {
                        error = "메모 내용을 입력하려면 메모 제목을 입력해 주세요."
                    } else {
                        scope.launch {
                            saving = true
                            error = null
                            try {
                                onSave(existing?.id, title, values, memoTitle.takeIf { it.isNotBlank() }, memoBody)
                                onDismissRequest()
                            } catch (failure: Exception) {
                                error = failure.message ?: "카드를 저장하지 못했습니다."
                            } finally {
                                saving = false
                            }
                        }
                    }
                },
            ) { Text(if (saving) "저장 중…" else "저장") }
        },
        dismissButton = {
            TextButton(enabled = !saving, onClick = onDismissRequest) { Text("취소") }
        },
    )
}
