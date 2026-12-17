using System;
using UnityEngine;

namespace FiberEmpire.Core
{
    public sealed class ContractProgress : MonoBehaviour
    {
        [SerializeField] private CompanyEconomy economy;
        public ContractDefinition ActiveContract { get; private set; }
        public event Action<ContractDefinition> ContractChanged;

        public void Begin(ContractDefinition contract)
        {
            if (contract == null) throw new ArgumentNullException(nameof(contract));
            ActiveContract = contract;
            ActiveContract.stage = ContractStage.PrepareCabinetPort;
            ContractChanged?.Invoke(ActiveContract);
        }

        public bool CompleteCurrentStage()
        {
            if (ActiveContract == null || ActiveContract.stage == ContractStage.Completed)
                return false;

            ActiveContract.stage++;
            if (ActiveContract.stage == ContractStage.Completed && economy != null)
                economy.AddReward(ActiveContract.reward);

            ContractChanged?.Invoke(ActiveContract);
            return true;
        }
    }
}
