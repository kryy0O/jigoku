using UnityEngine;

namespace Jigoku.Level3
{
    [AddComponentMenu("Jigoku/Level 3/Market Interlocks")]
    public sealed class FurnaceSeals : MonoBehaviour
    {
        public Level3Encounter encounter;
        public Door powerDoor;
        public Door deconDoor;
        public Transform deconCheckpoint;
        public Transform hallCheckpoint;
        public KeyPickup lineFuse;
        public KeyPickup reserveFuse;
        public KeyPickup coolant;
        public FuseCart lineCart, reserveCart;
        public ZombieSpawner electricalBreach;
        public ZombieSpawner pumpBreach;
        public TriggerZone electricalEntry;
        public TriggerZone pumpEntry;
        public float pressureWindow = 18f;
        public string returnLandmark = "airlock";

        float pressureUntil;
        PlayerInventory inventory;
        bool Cooling => pressureUntil > Time.time;
        bool Active => encounter.Player != null && !encounter.Player.IsDead;
        public string Objective
        {
            get
            {
                if (!powerDoor.IsOpen)
                {
                    int count = (Has(lineFuse) ? 1 : 0) + (Has(reserveFuse) ? 1 : 0);
                    if (count == 2) return "Electrical  /  Fit both fuses into the north switchboard";
                    if (!Has(lineFuse) && lineCart.Docked) return "Electrical  /  Collect the fuse at the orchard stall";
                    if (!Has(reserveFuse) && reserveCart.Docked) return "Electrical  /  Collect the fuse at the bakery";
                    if (count == 1) return Has(lineFuse) ? "Electrical  /  Push the east cart onto its pad" :
                        "Electrical  /  Push the west cart onto its pad";
                    return "Electrical  /  Walk against each cart to push it onto its marked pad";
                }
                if (Cooling) return $"Waterworks  /  Bleed the return valve by the {returnLandmark}   {Mathf.CeilToInt(pressureUntil - Time.time)}s";
                return Has(coolant) ? "Waterworks  /  Fit the wheel and prime the west pump" :
                    "Waterworks  /  Collect the valve wheel at the pump keeper's stall";
            }
        }

        bool Has(KeyPickup item) => inventory != null && inventory.HasKey(item.keyId);

        public void Energize()
        {
            if (!Active || powerDoor.IsOpen || !Has(lineFuse) || !Has(reserveFuse)) return;
            powerDoor.UnlockAndOpen();
            electricalBreach.ClearAll();
            encounter.Player.Heal(encounter.Player.maxHealth);
            encounter.Player.SetRespawnPoint(deconCheckpoint);
        }

        public void Prime()
        {
            if (!Active || !powerDoor.IsOpen || deconDoor.IsOpen || !Has(coolant)) return;
            if (!Cooling) pumpBreach.SpawnWave();
            pressureUntil = Time.time + pressureWindow;
        }

        public void Bleed()
        {
            if (!Active || !Cooling || deconDoor.IsOpen) return;
            pressureUntil = 0f;
            deconDoor.UnlockAndOpen();
            pumpBreach.ClearAll();
            encounter.Player.Heal(encounter.Player.maxHealth);
            encounter.Player.SetRespawnPoint(hallCheckpoint);
        }

        public void EnterElectrical()
        {
            if (Active && !powerDoor.IsOpen) electricalBreach.SpawnWave();
        }

        public void EnterPumpRoom()
        {
            if (!Active || !powerDoor.IsOpen || deconDoor.IsOpen) return;
            electricalBreach.ClearAll();
            pumpBreach.SpawnWave();
        }

        public void Bind(PlayerInventory items, PlayerHealth target)
        {
            inventory = items;
            electricalBreach.target = pumpBreach.target = target;
        }

        public void ClearEnemies()
        {
            electricalBreach.ClearAll();
            pumpBreach.ClearAll();
        }

        public void ResetDoors()
        {
            powerDoor.ResetDoor();
            deconDoor.ResetDoor();
        }

        public void Restore()
        {
            pressureUntil = 0f;
            electricalEntry.ResetTrigger();
            pumpEntry.ResetTrigger();
            if (!powerDoor.IsOpen)
            {
                inventory.RemoveKey(lineFuse.keyId);
                inventory.RemoveKey(reserveFuse.keyId);
                lineCart.ResetLock();
                reserveCart.ResetLock();
            }
            if (!deconDoor.IsOpen) RestoreItem(coolant);
        }

        void RestoreItem(KeyPickup item)
        {
            inventory.RemoveKey(item.keyId);
            item.gameObject.SetActive(true);
        }
    }
}
