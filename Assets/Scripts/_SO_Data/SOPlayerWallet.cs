using BlockeonsDratris.Core;
using UnityEngine;

namespace BlockeonsDratris.Data
{
    [CreateAssetMenu(fileName = "SOPlayerWallet", menuName = "BlockeonsDratris/Player Wallet")]
    public class SOPlayerWallet : ScriptableObject
    {
        [Header("Saldo Atual (Runtime)")]
        [SerializeField] private int gold;
        [SerializeField] private int crystals;

        private bool loaded;

        public int Gold { get { EnsureLoaded(); return gold; } }
        public int Crystals { get { EnsureLoaded(); return crystals; } }

        public event System.Action<int> OnGoldChanged;
        public event System.Action<int> OnCrystalsChanged;

        private void OnEnable() { loaded = false; }

        private void EnsureLoaded()
        {
            if (loaded) return;
            LoadFromSave();
        }

        // Lê do save e notifica a UI
        public void LoadFromSave()
        {
            var data = SaveSystem.Data;
            gold = data.gold;
            crystals = data.crystals;
            loaded = true;
            RefreshAll();
        }

        public void RefreshAll()
        {
            OnGoldChanged?.Invoke(gold);
            OnCrystalsChanged?.Invoke(crystals);
        }

        public void AddGold(int amount)
        {
            if (amount <= 0) return;
            EnsureLoaded();
            gold += amount;
            PersistGold();
        }

        public void AddCrystals(int amount)
        {
            if (amount <= 0) return;
            EnsureLoaded();
            crystals += amount;
            PersistCrystals();
        }

        public bool TrySpendGold(int amount)
        {
            EnsureLoaded();
            if (amount <= 0 || gold < amount) return false;
            gold -= amount;
            PersistGold();
            return true;
        }

        public bool TrySpendCrystals(int amount)
        {
            EnsureLoaded();
            if (amount <= 0 || crystals < amount) return false;
            crystals -= amount;
            PersistCrystals();
            return true;
        }

        // Para "New Game" ou testes: grava o novo saldo também no save
        public void ResetWallet(int startingGold = 0, int startingCrystals = 0)
        {
            gold = startingGold;
            crystals = startingCrystals;
            loaded = true;
            SaveSystem.Data.gold = gold;
            SaveSystem.Data.crystals = crystals;
            SaveSystem.Save();
            RefreshAll();
        }

        private void PersistGold()
        {
            SaveSystem.Data.gold = gold;
            SaveSystem.Save();
            OnGoldChanged?.Invoke(gold);
        }

        private void PersistCrystals()
        {
            SaveSystem.Data.crystals = crystals;
            SaveSystem.Save();
            OnCrystalsChanged?.Invoke(crystals);
        }
    }
}
