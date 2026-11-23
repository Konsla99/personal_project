package com.vtoree.memo.ui

import androidx.lifecycle.ViewModel
import androidx.lifecycle.ViewModelProvider
import androidx.lifecycle.viewModelScope
import com.vtoree.memo.data.DataCardEntity
import com.vtoree.memo.data.DEFAULT_LABEL_COLOR_HEX
import com.vtoree.memo.data.DetailMemoEntity
import com.vtoree.memo.data.LabelFieldDraft
import com.vtoree.memo.data.LabelListItem
import com.vtoree.memo.data.LabelWorkspace
import com.vtoree.memo.data.MemoRepository
import java.text.Collator
import java.util.Locale
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.combine
import kotlinx.coroutines.flow.flatMapLatest
import kotlinx.coroutines.flow.flowOf
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.flow.stateIn

@OptIn(ExperimentalCoroutinesApi::class)
class MemoViewModel(private val repository: MemoRepository) : ViewModel() {
    private val _labelSearch = MutableStateFlow("")
    private val _descending = MutableStateFlow(false)
    private val _cardSearch = MutableStateFlow("")
    private val _cardGridView = MutableStateFlow(false)
    private val _selectedLabelId = MutableStateFlow<String?>(null)
    private val _selectedLabelName = MutableStateFlow("")
    private val _selectedCardId = MutableStateFlow<String?>(null)

    val selectedLabelId: StateFlow<String?> = _selectedLabelId.asStateFlow()
    val selectedLabelName: StateFlow<String> = _selectedLabelName.asStateFlow()
    val selectedCardId: StateFlow<String?> = _selectedCardId.asStateFlow()
    val labelSearch: StateFlow<String> = _labelSearch.asStateFlow()
    val labelDescending: StateFlow<Boolean> = _descending.asStateFlow()
    val cardSearch: StateFlow<String> = _cardSearch.asStateFlow()
    val cardGridView: StateFlow<Boolean> = _cardGridView.asStateFlow()

    val allLabels: StateFlow<List<LabelListItem>> =
        repository.observeLabels().stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), emptyList())

    val labels: StateFlow<List<LabelListItem>> =
        combine(allLabels, _labelSearch, _descending) { labels, query, isDescending ->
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

    private val currentWorkspace: Flow<LabelWorkspace?> =
        _selectedLabelId.flatMapLatest { labelId ->
            if (labelId == null) flowOf(null) else repository.observeWorkspace(labelId).map { it }
        }

    val workspace: StateFlow<LabelWorkspace?> =
        currentWorkspace.stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), null)

    val visibleCards: StateFlow<List<CardListEntry>> =
        combine(workspace, _cardSearch) { current, query ->
            if (current == null) return@combine emptyList()
            val collator = Collator.getInstance(Locale.getDefault())
            val valuesByCard = current.values.groupBy { it.cardId }
            val memosByCard = current.memos.groupBy { it.cardId }
            val entries = current.cards
                .sortedWith { first, second ->
                    val compared = collator.compare(first.title, second.title)
                    if (compared == 0) first.id.compareTo(second.id) else compared
                }
                .map { card ->
                    CardListEntry(
                        card = card,
                        values = valuesByCard[card.id].orEmpty().associate { it.fieldId to it.value },
                        memos = memosByCard[card.id].orEmpty().sortedWith(
                            compareBy<DetailMemoEntity> { it.position }.thenBy { it.createdAt },
                        ),
                    )
                }
            if (query.isEmpty()) entries else entries.filter { entry ->
                entry.card.title.contains(query, ignoreCase = true) ||
                    current.fields.any { field ->
                        field.name.contains(query, ignoreCase = true) ||
                            entry.values[field.id].orEmpty().contains(query, ignoreCase = true)
                    } ||
                    entry.memos.any { memo ->
                        memo.title.contains(query, ignoreCase = true) || memo.body.contains(query, ignoreCase = true)
                    }
            }
        }.stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), emptyList())

    fun setLabelSearch(query: String) {
        _labelSearch.value = query
    }

    fun toggleLabelSort() {
        _descending.value = !_descending.value
    }

    fun setCardSearch(query: String) {
        _cardSearch.value = query
    }

    fun setCardGridView(isGrid: Boolean) {
        _cardGridView.value = isGrid
    }

    fun openLabel(labelId: String, labelName: String) {
        _selectedCardId.value = null
        _cardSearch.value = ""
        _selectedLabelName.value = labelName
        _selectedLabelId.value = labelId
    }

    fun showLabelHome() {
        _selectedCardId.value = null
        _cardSearch.value = ""
        _selectedLabelId.value = null
        _selectedLabelName.value = ""
    }

    fun openCard(cardId: String) {
        _selectedCardId.value = cardId
    }

    fun showCardList() {
        _selectedCardId.value = null
    }

    suspend fun saveLabel(labelId: String?, name: String, fields: List<LabelFieldDraft>) {
        repository.saveLabel(labelId, name, fields)
    }

    suspend fun saveLabel(labelId: String?, name: String, fields: List<LabelFieldDraft>, colorHex: String) {
        repository.saveLabel(labelId, name, fields, colorHex)
    }

    suspend fun deleteLabel(labelId: String) {
        repository.deleteLabel(labelId)
    }

    suspend fun saveCard(
        cardId: String?,
        title: String,
        values: Map<String, String>,
        initialMemoTitle: String?,
        initialMemoBody: String,
    ) {
        val labelId = checkNotNull(_selectedLabelId.value) { "라벨을 먼저 선택해 주세요." }
        repository.saveCard(cardId, labelId, title, values, initialMemoTitle, initialMemoBody)
    }

    suspend fun deleteCard(cardId: String) {
        val labelId = checkNotNull(_selectedLabelId.value) { "라벨을 먼저 선택해 주세요." }
        repository.deleteCard(labelId, cardId)
    }

    suspend fun saveMemo(memoId: String?, cardId: String, title: String, body: String) {
        repository.saveMemo(memoId, cardId, title, body)
    }

    suspend fun deleteMemo(cardId: String, memoId: String) {
        repository.deleteMemo(cardId, memoId)
    }
}

data class CardListEntry(
    val card: DataCardEntity,
    val values: Map<String, String>,
    val memos: List<DetailMemoEntity>,
)

class MemoViewModelFactory(private val repository: MemoRepository) : ViewModelProvider.Factory {
    override fun <T : ViewModel> create(modelClass: Class<T>): T {
        if (!modelClass.isAssignableFrom(MemoViewModel::class.java)) {
            throw IllegalArgumentException("지원하지 않는 ViewModel: ${modelClass.name}")
        }
        @Suppress("UNCHECKED_CAST")
        return MemoViewModel(repository) as T
    }
}
