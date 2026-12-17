using System;
using UnityEngine;

namespace FiberEmpire.Core
{
    public sealed class CompanyEconomy : MonoBehaviour
    {
        [SerializeField] private int revenuePerSubscriber = 55;
        [SerializeField] private int monthlyOperatingCost = 1800;

        public CompanyState State { get; private set; } = new CompanyState();
        public event Action<CompanyState> StateChanged;

        private void Awake()
        {
            State = SaveService.Load();
            StateChanged?.Invoke(State);
        }

        public bool CanAfford(int amount) => amount >= 0 && State.money >= amount;

        public bool Spend(int amount)
        {
            if (!CanAfford(amount)) return false;
            State.money -= amount;
            Publish();
            return true;
        }

        public void AddReward(int amount)
        {
            if (amount <= 0) return;
            State.money = checked(State.money + amount);
            Publish();
        }

        public void CompleteActivation(int monthlyPrice = 55)
        {
            State.subscribers++;
            State.money = checked(State.money + Mathf.Max(0, monthlyPrice));
            State.completedContracts++;
            Publish();
        }

        public int EstimateMonthlyBalance()
        {
            return State.subscribers * revenuePerSubscriber - monthlyOperatingCost;
        }

        public void SaveNow() => SaveService.Save(State);

        private void Publish()
        {
            SaveService.Save(State);
            StateChanged?.Invoke(State);
        }
    }
}
