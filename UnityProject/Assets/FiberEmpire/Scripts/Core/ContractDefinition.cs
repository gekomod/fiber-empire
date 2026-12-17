using System;
using UnityEngine;

namespace FiberEmpire.Core
{
    public enum ContractStage
    {
        PrepareCabinetPort,
        SplicePoleClosure,
        InstallCustomerOnt,
        TestAndActivate,
        Completed
    }

    [Serializable]
    public sealed class ContractDefinition
    {
        public string id;
        public string title;
        [Min(0)] public int reward = 1200;
        public ContractStage stage;
    }
}
