package com.vtoree.memo.ui

import androidx.lifecycle.ViewModel
import androidx.lifecycle.ViewModelProvider
import androidx.lifecycle.viewModelScope
import com.vtoree.memo.data.LabelFieldDraft
import com.vtoree.memo.data.LabelListItem
import com.vtoree.memo.data.MemoRepository
import java.text.Collator
import java.util.Locale
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.combine
import kotlinx.coroutines.flow.stateIn

class MemoViewModel(private val repository: MemoRepository) : ViewModel() {
    private val _labelSearch = MutableStateFlow("")
    private val _descending = MutableStateFlow(false)
    private val _selectedLabelId = MutableStateFlow<String?>(null)

    val selectedLabelId: StateFlow<String?> = _selectedLabelId.asStateFlow()
    val labelSearch: StateFlow<String> = _labelSearch.asStateFlow()
    val labelDescending: StateFlow<Boolean> = _descending.asStateFlow()

    val labels: StateFlow<List<LabelListItem>> =
        combine(repository.observeLabels(), _labelSearch, _descending) { labels, query, isDescending ->
            val collator = Collator.getInstance(Locale.getDefault())
            labels
                .filter { it.label.name.contains(query.trim(), ignoreCase = true) }
                .sortedWith { first, second ->
                    val compared = collator.compare(first.label.name, second.label.name)
                    when {
                        compared == 0 -> first.label.id.compareTo(second.label.id)
                        isDescending -> collator.compare(second.label.name, first.label.name)
                        else -> compared
                    }
                }
        }.stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), emptyList())

    fun setLabelSearch(query: String) {
        _labelSearch.value = query
    }

    fun toggleLabelSort() {
        _descending.value = !_descending.value
    }

    fun openLabel(labelId: String) {
        _selectedLabelId.value = labelId
    }

    fun showLabelHome() {
        _selectedLabelId.value = null
    }

    suspend fun saveLabel(labelId: String?, name: String, fields: List<LabelFieldDraft>) {
        repository.saveLabel(labelId, name, fields)
    }

    suspend fun deleteLabel(labelId: String) {
        repository.deleteLabel(labelId)
    }
}

class MemoViewModelFactory(private val repository: MemoRepository) : ViewModelProvider.Factory {
    override fun <T : ViewModel> create(modelClass: Class<T>): T {
        if (!modelClass.isAssignableFrom(MemoViewModel::class.java)) {
            throw IllegalArgumentException("지원하지 않는 ViewModel: ${modelClass.name}")
        }
        @Suppress("UNCHECKED_CAST")
        return MemoViewModel(repository) as T
    }
}
