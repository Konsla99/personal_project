package com.vtoree.memo.ui.cards

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.AlertDialog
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
import com.vtoree.memo.data.DetailMemoEntity
import kotlinx.coroutines.launch

@Composable
fun MemoEditorDialog(
    existing: DetailMemoEntity?,
    onDismissRequest: () -> Unit,
    onSave: suspend (String?, String, String) -> Unit,
) {
    var title by remember(existing?.id) { mutableStateOf(existing?.title.orEmpty()) }
    var body by remember(existing?.id) { mutableStateOf(existing?.body.orEmpty()) }
    var error by remember(existing?.id) { mutableStateOf<String?>(null) }
    var saving by remember(existing?.id) { mutableStateOf(false) }
    val scope = rememberCoroutineScope()

    AlertDialog(
        onDismissRequest = onDismissRequest,
        title = { Text(if (existing == null) "메모 추가" else "메모 수정") },
        text = {
            Column(
                modifier = Modifier
                    .fillMaxWidth()
                    .heightIn(max = 500.dp)
                    .verticalScroll(rememberScrollState()),
                verticalArrangement = Arrangement.spacedBy(12.dp),
            ) {
                OutlinedTextField(
                    value = title,
                    onValueChange = { title = it; error = null },
                    modifier = Modifier.fillMaxWidth(),
                    label = { Text("메모 제목") },
                    singleLine = true,
                )
                OutlinedTextField(
                    value = body,
                    onValueChange = { body = it },
                    modifier = Modifier.fillMaxWidth(),
                    label = { Text("메모 내용") },
                    minLines = 5,
                )
                error?.let { Text(it, color = androidx.compose.material3.MaterialTheme.colorScheme.error) }
            }
        },
        confirmButton = {
            TextButton(
                enabled = !saving,
                onClick = {
                    if (title.isBlank()) {
                        error = "메모 제목을 입력해 주세요."
                    } else {
                        scope.launch {
                            saving = true
                            error = null
                            try {
                                onSave(existing?.id, title, body)
                                onDismissRequest()
                            } catch (failure: Exception) {
                                error = failure.message ?: "메모를 저장하지 못했습니다."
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
