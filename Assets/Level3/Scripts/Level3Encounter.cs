using UnityEngine;
using UnityEngine.AI;

namespace Jigoku.Level3
{
    [DefaultExecutionOrder(-200)]
    public sealed class Level3Encounter : MonoBehaviour
    {
        public Transform arrival;
        public NavMeshData navigation;
        public GameObject previewPlayer;
        public KeyPickup[] marketKeys;
        public Door[] marketGates;
        public FuseCart[] carts;
        public KeyPickup bakeryKey;
        public KeyPickup safeKey;
        public Door safe;
        public Door winchGate;
        public Lever winch;
        public Transform[] landings;
        public ZombieAI[] streetResidents;
        public int[] residentAreas;

        public PlayerHealth Player { get; private set; }
        public bool Cleared { get; private set; }
        NavMeshDataInstance mesh;
        PlayerInventory inventory;
        int area;

        void OnEnable()
        {
            if (navigation != null) mesh = NavMesh.AddNavMeshData(navigation, transform.position, transform.rotation);
            AssignTargets();
            foreach (Door gate in marketGates) gate.onOpened.AddListener(GateOpened);
            safe.onOpened.AddListener(RevealKey);
            winch.onActivated.AddListener(RaiseGate);
        }

        void OnDisable()
        {
            foreach (Door gate in marketGates) gate.onOpened.RemoveListener(GateOpened);
            safe.onOpened.RemoveListener(RevealKey);
            winch.onActivated.RemoveListener(RaiseGate);
            if (mesh.valid) mesh.Remove();
        }

        void Start()
        {
            if (previewPlayer != null && previewPlayer.activeInHierarchy) Enter(previewPlayer);
        }

        public void EnterTaggedPlayer() => Enter(GameObject.FindGameObjectWithTag("Player"));

        public void Bind(GameObject avatar)
        {
            if (Player != null || avatar == null || !avatar.CompareTag("Player")) return;
            if (!avatar.TryGetComponent(out PlayerHealth health)) health = avatar.AddComponent<PlayerHealth>();
            Player = health;
            if (!avatar.TryGetComponent(out inventory)) inventory = avatar.AddComponent<PlayerInventory>();
            if (!avatar.TryGetComponent(out PlayerInteractor interactor)) interactor = avatar.AddComponent<PlayerInteractor>();
            interactor.health = health;
            if (!avatar.TryGetComponent<LabCartPusher>(out _)) avatar.AddComponent<LabCartPusher>();
            if (avatar.TryGetComponent(out PlayerMove sharedMovement))
            {
                // The shared capsule keeps its CharacterController, mesh and orbit camera
                var townMovement = avatar.AddComponent<Level3PreviewController>();
                townMovement.encounter = this;
                townMovement.eyes = Camera.main.transform;
                townMovement.jumpHeight = sharedMovement.jumpHeight;
                sharedMovement.enabled = false;
                interactor.viewPoint = avatar.transform;
                interactor.originHeight = .3f;
            }
            health.SetRespawnPoint(arrival);
            health.onRespawned.AddListener(RestoreArea);
            RestoreArea();

            // If the player skipped Level 2's goal, still moves the GameManager on to Level 3
            if (GameManager.Instance != null) GameManager.Instance.LevelCleared(2);
        }

        void OnDestroy()
        {
            if (Player != null) Player.onRespawned.RemoveListener(RestoreArea);
        }

        public void Enter(GameObject avatar)
        {
            Bind(avatar);
            if (Player != null && Player.gameObject == avatar) Restart();
        }

        public void Restart()
        {
            if (Player == null) return;
            Cleared = false;
            area = 0;
            foreach (Door gate in marketGates) gate.ResetDoor();
            Player.SetRespawnPoint(arrival);
            Player.RespawnNow();
        }

        void RevealKey() => marketKeys[1].gameObject.SetActive(true);

        void RaiseGate()
        {
            if (area == 2 && winchGate.IsOpen) marketGates[2].UnlockAndOpen();
            else winch.ResetLever();
        }

        // A successful E interaction advances the checkpoint once
        void GateOpened()
        {
            if (Player == null || area >= marketGates.Length || !marketGates[area].IsOpen) return;
            Player.SetRespawnPoint(landings[area]);
            Player.Heal(Player.maxHealth);
            if (GameManager.Instance != null) GameManager.Instance.ShowHint("Checkpoint reached!", 2.5f);
            area++;
            if (area == 1) safeKey.gameObject.SetActive(true);
            AssignTargets();
        }

        // Reveal a whole group on entry and keep earlier groups in the town
        void AssignTargets()
        {
            for (int i = 0; i < streetResidents.Length; i++)
            {
                var zombie = streetResidents[i];
                bool unlocked = Player != null && residentAreas[i] <= area;
                zombie.gameObject.SetActive(unlocked);
                if (!unlocked) continue;
                bool pursuit = area == 3 && residentAreas[i] >= 2;
                bool hunting = !Cleared && (residentAreas[i] == area || pursuit);
                zombie.SetTarget(hunting ? Player : null);
                var agent = zombie.GetComponent<NavMeshAgent>();
                if (agent.isOnNavMesh)
                {
                    if (!hunting) agent.ResetPath();
                    agent.isStopped = !hunting;
                    if (hunting && pursuit) zombie.Wake();
                }
            }
        }

        void RestoreArea()
        {
            for (int i = 0; i < marketKeys.Length; i++)
            {
                inventory.RemoveKey(marketKeys[i].keyId);
                marketKeys[i].gameObject.SetActive(i >= area);
            }
            inventory.RemoveKey(bakeryKey.keyId);
            inventory.RemoveKey(safeKey.keyId);
            bakeryKey.gameObject.SetActive(false);
            safeKey.gameObject.SetActive(area == 1);
            if (area == 0) foreach (var cart in carts) cart.ResetLock();
            if (area <= 1) { safe.ResetDoor(); marketKeys[1].gameObject.SetActive(false); }
            if (area <= 2) { winchGate.ResetDoor(); winch.ResetLever(); }
            foreach (var zombie in streetResidents)
                if (zombie.gameObject.activeInHierarchy) zombie.ResetZombie();
            AssignTargets();
        }

        public void Complete()
        {
            if (Player == null || Player.IsDead || area != marketGates.Length) return;
            Cleared = true;
            AssignTargets();

            // Level 3 is the last level -> shows the Win panel
            if (GameManager.Instance != null) GameManager.Instance.LevelCleared(3);
        }

        // Objective text goes to the shared hint text instead of OnGUI
        void Update()
        {
            if (GameManager.Instance == null) return;
            bool active = Player != null && !Player.IsDead && !Cleared;
            GameManager.Instance.SetObjective(active ? CurrentObjective() : "");
            // Sprint tip goes to the bottom prompt text in the final area (hidden while an [E] prompt shows)
            GameManager.Instance.SetIdlePrompt(active && area >= marketGates.Length ? "Hold [Shift] to sprint" : "");
        }

        string CurrentObjective()
        {
            if (area == 0) return inventory.HasKey(marketKeys[0].keyId) && inventory.HasKey(bakeryKey.keyId)
                ? "Use both keys at the market gate [E]" : "Dock both carts and collect the Orchard and Bakery Keys";
            if (area == 1) return inventory.HasKey(marketKeys[1].keyId) ? "Open the waterworks gate [E]"
                : safe.IsOpen ? "Take the gate key from the open safe" : inventory.HasKey(safeKey.keyId) ? "Unlock the iron safe in the west yard [E]" : "Find the Safe Key at the pump keeper's stall";
            if (area == 2) return winchGate.IsOpen ? "Pull the winch lever inside [E]"
                : inventory.HasKey(marketKeys[2].keyId) ? "Unlock the winch enclosure [E]" : "Find the Winch Key at the watch booth";
            return "";
        }
    }
}
