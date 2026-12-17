using System;
using UnityEngine;

namespace FiberEmpire.Core
{
    [Serializable]
    public sealed class CompanyState
    {
        public int schemaVersion = 1;
        public string companyName = "FiberNet";
        public int money = 25000;
        public int subscribers;
        public int oltCapacity = 128;
        public int completedContracts;
        public int hiredTechnicians;
        public int serviceVans = 1;
    }
}
