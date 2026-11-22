package com.vtoree.memo.ui

import androidx.activity.compose.BackHandler
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import com.vtoree.memo.ui.cards.CardDetailScreen
import com.vtoree.memo.ui.cards.CardListScreen
import com.vtoree.memo.ui.labels.LabelHomeScreen

@Composable
fun MemoApp(viewModel: MemoViewModel) {
    val selectedLabelId by viewModel.selectedLabelId.collectAsState()
    val selectedLabelName by viewModel.selectedLabelName.collectAsState()
    val selectedCardId by viewModel.selectedCardId.collectAsState()
    val workspace by viewModel.workspace.collectAsState()
    val cards by viewModel.visibleCards.collectAsState()
    val currentWorkspace = workspace

    BackHandler(enabled = selectedCardId != null) { viewModel.showCardList() }
    BackHandler(enabled = selectedCardId == null && selectedLabelId != null) { viewModel.showLabelHome() }

    LaunchedEffect(selectedCardId, workspace, cards) {
        if (selectedCardId != null && workspace != null && cards.none { it.card.id == selectedCardId }) {
            viewModel.showCardList()
        }
    }

    if (selectedLabelId == null) {
        LabelHomeScreen(viewModel)
    } else if (selectedCardId == null) {
        CardListScreen(viewModel)
    } else {
        val selectedCard = cards.firstOrNull { it.card.id == selectedCardId }
        if (selectedCard != null && currentWorkspace != null) {
            CardDetailScreen(
                labelName = selectedLabelName,
                selectedCardId = selectedCard.card.id,
                cards = cards,
                fields = currentWorkspace.fields,
                onShowList = viewModel::showCardList,
                onSelectCard = viewModel::openCard,
                onSaveCard = viewModel::saveCard,
                onDeleteCard = viewModel::deleteCard,
                onSaveMemo = viewModel::saveMemo,
                onDeleteMemo = viewModel::deleteMemo,
            )
        } else {
            CardListScreen(viewModel)
        }
    }
}
