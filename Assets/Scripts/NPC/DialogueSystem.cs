using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;
using Aetherion.Core;

namespace Aetherion.NPC
{
    [Serializable]
    public class DialogueData
    {
        public string id;
        public string name;
        public List<DialogueNode> dialogueNodes;
 
        public string NpcId => id;
        public string NpcName => name;
        public DialogueNode[] Nodes => dialogueNodes?.ToArray();
 
        public DialogueNode GetStartNode()
        {
            if (dialogueNodes == null || dialogueNodes.Count == 0) return null;
            foreach (var node in dialogueNodes)
            {
                if (string.Equals(node.nodeId, "start", StringComparison.OrdinalIgnoreCase))
                    return node;
            }
            return dialogueNodes[0];
        }
 
        public DialogueNode GetNode(string nodeId)
        {
            if (dialogueNodes == null || string.IsNullOrEmpty(nodeId)) return null;
            foreach (var node in dialogueNodes)
                if (node.nodeId == nodeId) return node;
            return null;
        }
    }
 
    [Serializable]
    public class DialogueNode
    {
        public string nodeId;
        public string speaker;
        public string text;
        public string condition;    // e.g. "quest:main_01:completed", "reputation:>50"
        public List<DialogueResponse> responses;
        public string nextNodeId;   // if no responses
        public string triggerEvent; // event to fire when this node is shown
        public string giveItemId;
        public string startQuestId;
        public bool isEnd;
    }

    [Serializable]
    public class DialogueResponse
    {
        public string text;
        public string nextNodeId;
        public string condition;
        public string triggerEvent;
        public float  relationshipDelta;
        public string[] effects;
 
        public bool IsAvailable()
        {
            // Default to available; conditional logic may be added later.
            return true;
        }
 
        public void Execute()
        {
            // Execute response effects. Effects are currently handled elsewhere.
        }
    }

    /// <summary>
    /// Dialogue system. Loads dialogue trees from JSON and drives the dialogue UI.
    /// Supports conditions, branching, quest triggers, and item giving.
    /// </summary>
    public class DialogueSystem : AetherionSystem<DialogueSystem>
    {
        private Dictionary<string, DialogueData> _dialogues = new();
        private DialogueData  _currentDialogue;
        private DialogueNode  _currentNode;
        private GameObject    _currentInteractor;
        private Action        _onDialogueEnd;

        protected override void Awake()
        {
            base.Awake();
            LoadDialogues();
        }

        private void LoadDialogues()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Data", "dialogues.json");
            if (!File.Exists(path)) { Debug.LogWarning("[DialogueSystem] dialogues.json not found."); return; }

            var list = JsonConvert.DeserializeObject<List<DialogueData>>(File.ReadAllText(path));
            foreach (var d in list) _dialogues[d.NpcId] = d;
            Debug.Log($"[DialogueSystem] Loaded {_dialogues.Count} dialogue trees.");
        }

        public void StartDialogue(string npcId, GameObject interactor, Action onEnd = null)
        {
            if (!_dialogues.TryGetValue(npcId, out var dialogue))
            {
                Debug.LogWarning($"[DialogueSystem] No dialogue for NPC '{npcId}'.");
                onEnd?.Invoke();
                return;
            }

            _currentDialogue   = dialogue;
            _currentInteractor = interactor;
            _onDialogueEnd     = onEnd;

            // Find first valid node
            var startNode = FindFirstValidNode();
            if (startNode == null)
            {
                EndDialogue();
                return;
            }

            ShowNode(startNode);
            ServiceLocator.Get<UI.UIManager>()?.ShowDialogueUI(true);
        }

        private DialogueNode FindFirstValidNode()
        {
            foreach (var node in _currentDialogue.Nodes)
            {
                if (string.IsNullOrEmpty(node.condition) || EvaluateCondition(node.condition))
                    return node;
            }
            return _currentDialogue.Nodes.Length > 0 ? _currentDialogue.Nodes[0] : null;
        }

        private void ShowNode(DialogueNode node)
        {
            _currentNode = node;

            // Trigger events
            if (!string.IsNullOrEmpty(node.triggerEvent))
                ProcessTrigger(node.triggerEvent);
 
            // Give item
            if (!string.IsNullOrEmpty(node.giveItemId))
                ServiceLocator.Get<Inventory.InventorySystem>()?.AddItem(node.giveItemId);
 
            // Start quest
            if (!string.IsNullOrEmpty(node.startQuestId))
                ServiceLocator.Get<Quest.QuestSystem>()?.StartQuest(node.startQuestId);

            // Update UI
            var ui = ServiceLocator.Get<UI.UIManager>();
            ui?.UpdateDialogueNode(_currentDialogue, node);

            if (node.IsEnd)
            {
                EndDialogue();
                return;
            }

            // Auto-advance if no responses
            if ((node.responses == null || node.responses.Count == 0) && !string.IsNullOrEmpty(node.nextNodeId))
            {
                var next = FindNodeById(node.nextNodeId);
                if (next != null) ShowNode(next);
                else EndDialogue();
            }
        }

        public void SelectChoice(int choiceIndex)
        {
            if (_currentNode?.responses == null || choiceIndex >= _currentNode.responses.Count) return;
 
            var choice = _currentNode.responses[choiceIndex];

            // Relationship change
            if (choice.RelationshipDelta != 0f)
            {
                var npcBrain = FindNPCBrain(_currentDialogue.NpcId);
                npcBrain?.GetComponent<NPCRelationship>()?.ModifyRelationship(_currentInteractor, choice.RelationshipDelta);
            }

            // Trigger
            if (!string.IsNullOrEmpty(choice.triggerEvent))
            ProcessTrigger(choice.triggerEvent);
 
            // Advance
            if (!string.IsNullOrEmpty(choice.nextNodeId))
            {
                var next = FindNodeById(choice.nextNodeId);
                if (next != null) { ShowNode(next); return; }
            }

            EndDialogue();
        }

        public void EndDialogue()
        {
            _currentDialogue   = null;
            _currentNode       = null;
            _currentInteractor = null;
            ServiceLocator.Get<UI.UIManager>()?.ShowDialogueUI(false);
            _onDialogueEnd?.Invoke();
            _onDialogueEnd = null;
        }

        private DialogueNode FindNodeById(string id)
        {
            if (_currentDialogue == null) return null;
            foreach (var node in _currentDialogue.Nodes)
                if (node.nodeId == id) return node;
            return null;
        }

        private bool EvaluateCondition(string condition)
        {
            // Simple condition parser: "quest:id:status", "reputation:>50", "item:id"
            if (string.IsNullOrEmpty(condition)) return true;

            var parts = condition.Split(':');
            return parts[0] switch
            {
                "quest"      => EvaluateQuestCondition(parts),
                "reputation" => EvaluateReputationCondition(parts),
                "item"       => ServiceLocator.Get<Inventory.InventorySystem>()?.HasItem(parts[1]) ?? false,
                "level"      => EvaluateLevelCondition(parts),
                _            => true
            };
        }

        private bool EvaluateQuestCondition(string[] parts)
        {
            if (parts.Length < 3) return true;
            var qs = ServiceLocator.Get<Quest.QuestSystem>();
            return parts[2] switch
            {
                "active"    => qs?.IsQuestActive(parts[1]) ?? false,
                "completed" => qs?.IsQuestCompleted(parts[1]) ?? false,
                "not_started" => !(qs?.IsQuestActive(parts[1]) ?? false) && !(qs?.IsQuestCompleted(parts[1]) ?? false),
                _ => true
            };
        }

        private bool EvaluateReputationCondition(string[] parts)
        {
            if (parts.Length < 2) return true;
            // parts[1] = ">50" or "<-20" etc.
            return true; // simplified
        }

        private bool EvaluateLevelCondition(string[] parts)
        {
            if (parts.Length < 2) return true;
            var rpg = ServiceLocator.Get<RPG.LevelSystem>();
            int playerLevel = rpg?.CurrentLevel ?? 1;
            return int.TryParse(parts[1], out int req) && playerLevel >= req;
        }

        private void ProcessTrigger(string trigger)
        {
            // e.g. "quest:start:main_01", "faction:+10:merchants"
            Debug.Log($"[DialogueSystem] Trigger: {trigger}");
        }

        private NPCBrain FindNPCBrain(string npcId)
        {
            var all = FindObjectsByType<NPCBrain>(FindObjectsSortMode.None);
            foreach (var npc in all)
                if (npc.NpcId == npcId) return npc;
            return null;
        }
    }

}
