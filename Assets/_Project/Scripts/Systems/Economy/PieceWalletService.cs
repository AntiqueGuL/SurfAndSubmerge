using System;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Systems.Economy
{
    /// <summary>
    /// Holds the player's character/board shard balances and persists them via
    /// <see cref="ISaveManager"/>. Mirrors <see cref="WalletService"/>'s shape exactly.
    /// Registers as <see cref="IPieceWallet"/>.
    /// </summary>
    public sealed class PieceWalletService : MonoBehaviour, IPieceWallet
    {
        private const string SaveKey = "pieces";

        private int _characterPieces;
        private int _boardPieces;
        private ISaveManager _save;

        public event Action<PieceType, int> OnBalanceChanged;

        private void Awake() => ServiceLocator.Register<IPieceWallet>(this);
        private void OnDestroy() => ServiceLocator.Unregister<IPieceWallet>();

        private void Start()
        {
            ServiceLocator.TryGet(out _save);
            var data = _save?.Load<PieceWalletSaveData>(SaveKey, null);
            if (data != null)
            {
                _characterPieces = Mathf.Max(0, data.characterPieces);
                _boardPieces = Mathf.Max(0, data.boardPieces);
            }
        }

        public int Get(PieceType piece) => piece == PieceType.Character ? _characterPieces : _boardPieces;

        public void Add(PieceType piece, int amount)
        {
            if (amount <= 0)
                return;

            SetBalance(piece, Get(piece) + amount);
        }

        public bool TrySpend(PieceType piece, int amount)
        {
            if (amount <= 0)
                return true;
            if (Get(piece) < amount)
                return false;

            SetBalance(piece, Get(piece) - amount);
            return true;
        }

        private void SetBalance(PieceType piece, int value)
        {
            if (piece == PieceType.Character)
                _characterPieces = value;
            else
                _boardPieces = value;

            Persist();
            OnBalanceChanged?.Invoke(piece, value);
        }

        private void Persist() =>
            _save?.Save(SaveKey, new PieceWalletSaveData { characterPieces = _characterPieces, boardPieces = _boardPieces });
    }
}
