using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// Shared select/unlock list for the character and board panels. Subclasses adapt one
    /// catalog + service pair; spending happens here (from the coin/pearl wallet or the piece
    /// pool named by <see cref="PieceKind"/>), because the unlockable services intentionally
    /// know nothing about cost.
    /// </summary>
    public abstract class UnlockListPanel : MonoBehaviour
    {
        [Tooltip("List container the rows are built under.")]
        [SerializeField] private Transform _content;

        private IWallet _wallet;
        private IPieceWallet _pieces;

        protected abstract int EntryCount { get; }
        protected abstract (string id, string name, string description, bool starter, UnlockMethod method, int cost) Entry(int index);
        protected abstract string SelectedId { get; }
        protected abstract bool IsUnlocked(string id);
        protected abstract bool Select(string id);
        protected abstract bool Unlock(string id);

        /// <summary>Which shard pool UnlockMethod.Pieces draws from for this panel.</summary>
        protected abstract PieceType PieceKind { get; }

        private void OnEnable()
        {
            ServiceLocator.TryGet(out _wallet);
            ServiceLocator.TryGet(out _pieces);
            if (_wallet != null)
                _wallet.OnBalanceChanged += OnWalletChanged;
            if (_pieces != null)
                _pieces.OnBalanceChanged += OnPieceChanged;
            Rebuild();
        }

        private void OnDisable()
        {
            if (_wallet != null)
                _wallet.OnBalanceChanged -= OnWalletChanged;
            if (_pieces != null)
                _pieces.OnBalanceChanged -= OnPieceChanged;
        }

        private void OnWalletChanged(CurrencyType _, int __) => Rebuild();
        private void OnPieceChanged(PieceType _, int __) => Rebuild();

        private void Rebuild()
        {
            if (_content == null)
                return;

            MenuUiFactory.Clear(_content);

            for (int i = 0; i < EntryCount; i++)
            {
                var (id, name, description, starter, method, cost) = Entry(i);
                if (string.IsNullOrEmpty(id))
                    continue;

                var row = MenuUiFactory.MakeRow(_content, $"Row_{id}");
                bool unlocked = starter || IsUnlocked(id);
                bool selected = id == SelectedId;

                if (selected)
                {
                    MenuUiFactory.SetRowTexts(row, name, "EQUIPPED", MenuUiFactory.Gold);
                    continue; // the equipped item needs no action button
                }

                if (unlocked)
                {
                    MenuUiFactory.SetRowTexts(row, name, description, MenuUiFactory.TextDim);
                    MenuUiFactory.MakeRowButton(row, "SELECT", MenuUiFactory.Accent)
                        .onClick.AddListener(() => OnSelect(id));
                    continue;
                }

                BuildLockedRow(row, id, name, description, method, cost);
            }
        }

        private void BuildLockedRow(RectTransform row, string id, string name, string description,
            UnlockMethod method, int cost)
        {
            switch (method)
            {
                case UnlockMethod.Pearls:
                    MenuUiFactory.SetRowTexts(row, name, $"{cost:N0} PEARLS — {description}", MenuUiFactory.TextDim);
                    MenuUiFactory.MakeRowButton(row, "UNLOCK", MenuUiFactory.Pearl)
                        .onClick.AddListener(() => OnUnlock(id, method, cost));
                    break;

                case UnlockMethod.Pieces:
                {
                    int owned = _pieces != null ? _pieces.Get(PieceKind) : 0;
                    bool enough = owned >= cost;
                    MenuUiFactory.SetRowTexts(row, name, $"{owned}/{cost} PIECES — {description}",
                        enough ? MenuUiFactory.Gold : MenuUiFactory.TextDim);
                    var button = MenuUiFactory.MakeRowButton(row, "UNLOCK",
                        enough ? MenuUiFactory.Accent : MenuUiFactory.RowColor);
                    button.interactable = enough;
                    button.onClick.AddListener(() => OnUnlock(id, method, cost));
                    break;
                }

                default: // Coins
                    MenuUiFactory.SetRowTexts(row, name, $"{cost:N0} COINS — {description}", MenuUiFactory.TextDim);
                    MenuUiFactory.MakeRowButton(row, "UNLOCK", MenuUiFactory.AccentDark)
                        .onClick.AddListener(() => OnUnlock(id, method, cost));
                    break;
            }
        }

        private void OnSelect(string id)
        {
            if (Select(id))
                Rebuild();
        }

        private void OnUnlock(string id, UnlockMethod method, int cost)
        {
            bool spent = method switch
            {
                UnlockMethod.Coins => _wallet != null && _wallet.TrySpend(CurrencyType.Coins, cost),
                UnlockMethod.Pearls => _wallet != null && _wallet.TrySpend(CurrencyType.Pearls, cost),
                UnlockMethod.Pieces => _pieces != null && _pieces.TrySpend(PieceKind, cost),
                _ => false,
            };
            if (!spent)
                return;

            if (!Unlock(id)) // unlock refused — refund
            {
                switch (method)
                {
                    case UnlockMethod.Coins: _wallet.Add(CurrencyType.Coins, cost); break;
                    case UnlockMethod.Pearls: _wallet.Add(CurrencyType.Pearls, cost); break;
                    case UnlockMethod.Pieces: _pieces.Add(PieceKind, cost); break;
                }
            }

            Rebuild();
        }
    }
}
