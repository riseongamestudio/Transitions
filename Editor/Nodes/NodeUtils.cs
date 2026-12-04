using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RiseOn.Utils.Editor;
using RiseOn.Utils.Editor.SearchWindow;
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Transitions.Editor {
    /// <summary>
    /// What the Inspector does the same on every list of nodes: that of a target, a branch, or an unbound target.<br/>
    /// Adding one picks it in one list by name, as code completion does: a property writing a member worth writing, or a branch following a member to an object.<br/>
    /// Picking a branch steps on from the type it reaches until Branch Here ends the path; its row shows the arrow of a folder.<br/>
    /// Every row shows the icon of the member's type, named in brackets after it.<br/>
    /// Two interfaces declaring one name are two rows, each named with its interface, as <c>IA.Value</c>.
    /// </summary>
    internal static class NodeUtils {
        /// <summary>
        /// Opens the window picking a node for a list of nodes of <paramref name="type"/> under <paramref name="button"/>, None first; <paramref name="add"/> gets a maker of the node picked, called once for each value the list is drawn for, null for None.<br/>
        /// Includes properties alongside branches when <paramref name="withProperties"/>.
        /// </summary>
        public static void ShowAdd(Rect button, Type type, bool withProperties, Action<Func<object>> add) {
            ChoiceSearchWindow window = null;
            var tooltips = new Dictionary<string, string>();
            var choices = ListChoices(type, withProperties, tooltips).Prepend(SearchChoice<Pick>.None());

            window = ChoiceSearchWindow.Open(button, "Node", choices, (Pick picked) => {
                if (picked == null) add(() => null);
                else if (picked.IsBranch) Follow(window, type, add, new List<PropertyInfo> { picked.Member }, tooltips);
                else add(() => TargetTypeUtils.CreateProperty(type, picked.Member));
            });

            window.rootVisualElement.RegisterCallback<TooltipEvent>(evt => {
                for (var element = evt.target as VisualElement; element != null; element = element.parent) {
                    if (string.IsNullOrEmpty(element.tooltip) || !tooltips.TryGetValue(element.tooltip, out var fullName)) continue;

                    evt.tooltip = fullName;
                    evt.rect = element.worldBound;
                    evt.StopImmediatePropagation();
                    return;
                }
            }, TrickleDown.TrickleDown);

            // Each step lists Branch Here first, ending the path at the type reached, then the members going on from it.
            static void Follow(ChoiceSearchWindow window, Type type, Action<Func<object>> add, List<PropertyInfo> hops, Dictionary<string, string> tooltips) {
                var reached = hops[^1].PropertyType;
                var path = MemberAccess.GetPathId(type, hops);
                var steps = ListChoices(reached, false, tooltips)
                    .Prepend(new SearchChoice<Pick>($"Branch Here   ({reached.GetNiceName()})", new Pick(null, true), icon: () => TargetTypeUtils.GetIcon(reached), labelSearch: "Branch Here"));

                window.Present($"{type.GetNiceName()}.{MemberAccess.GetDisplayName(path, type)}", steps, (Pick next) => {
                    if (next.Member == null) {
                        add(() => TargetTypeUtils.CreateBranch(type, path, reached));
                        return;
                    }

                    hops.Add(next.Member);
                    Follow(window, type, add, hops, tooltips);
                });
            }

            // The members of type a node starts from, by name, a property before a branch of the same name; the properties left out when withProperties is false,
            // as on a branch's later steps.
            static IEnumerable<SearchChoice<Pick>> ListChoices(Type type, bool withProperties, Dictionary<string, string> tooltips) {
                tooltips.Clear();
                var properties = withProperties ? TargetTypeUtils.ListMembers(type).Select(member => new Pick(member, false)) : Enumerable.Empty<Pick>();
                var picks = properties
                    .Concat(MemberAccess.ListReadable(type).Select(member => new Pick(member, true)))
                    .OrderBy(pick => pick.Member.Name, StringComparer.Ordinal)
                    .ThenBy(pick => MemberAccess.GetId(type, pick.Member), StringComparer.Ordinal)
                    .ThenBy(pick => pick.IsBranch);

                return picks.Select(pick => {
                    var member = pick.Member;
                    var id = MemberAccess.GetId(type, member);
                    var label = $"{MemberAccess.GetDisplayName(id, type)}   ({member.PropertyType.GetNiceName()})";
                    var fullName = MemberAccess.GetFullName(id, type);
                    tooltips[label] = fullName;
                    return new SearchChoice<Pick>(label, pick, null,
                        () => TargetTypeUtils.GetIcon(member.PropertyType), labelSearch: fullName, hasNextStep: pick.IsBranch);
                });
            }
        }

        /// <summary>
        /// The object the nodes of the list holding <paramref name="property"/> write on now, as the Inspector sees it: a target's object, an unbound target's preview object, or what a branch reaches from that of the list holding it; null when there is none.
        /// </summary>
        public static object FindObject(InspectorProperty property) {
            for (var parent = property.Parent; parent != null; parent = parent.Parent) {
                switch (parent.ValueEntry?.WeakSmartValue) {
                    case IUntypedTarget target:
                        return target.Object;
                    case IUntypedBranch branch:
                        var from = FindObject(parent);
                        return from == null ? null : branch.Reach(from);
                    case IUntypedNodes:
                        return UnboundPreview.Get(parent);
                }
            }

            return null;
        }

        /// <summary>
        /// Adds a node made by <paramref name="make"/> to the list <paramref name="nodes"/> gives of each value of <paramref name="property"/>.
        /// </summary>
        public static void Add(InspectorProperty property, Func<object, IUntypedNodes> nodes, Func<object> make) {
            property.RecordForUndo("Add Transition Node", true);
            for (var i = 0; i < property.ValueEntry.ValueCount; i++) nodes(property.ValueEntry.WeakValues[i]).TryAdd(make());

            property.ValueEntry.WeakValues.ForceMarkDirty();
            property.State.Expanded = true;
        }

        public static void Move<TNode>(InspectorProperty property, Func<object, IList<TNode>> nodes, int from, int to) {
            property.RecordForUndo("Move Transition Node", true);
            for (var i = 0; i < property.ValueEntry.ValueCount; i++) {
                var list = nodes(property.ValueEntry.WeakValues[i]);
                if (from >= list.Count || to >= list.Count) continue;

                var node = list[from];
                list.RemoveAt(from);
                list.Insert(to, node);
            }

            property.ValueEntry.WeakValues.ForceMarkDirty();
        }

        public static void Remove<TNode>(InspectorProperty property, Func<object, IList<TNode>> nodes, int index) {
            property.RecordForUndo("Remove Transition Node", true);
            for (var i = 0; i < property.ValueEntry.ValueCount; i++) {
                var list = nodes(property.ValueEntry.WeakValues[i]);
                if (index >= list.Count) continue;

                list.RemoveAt(index);
            }

            property.ValueEntry.WeakValues.ForceMarkDirty();
        }

        /// <summary>
        /// Window picks and menu items run outside any drawing; the change waits for the Inspector's next repaint, made to happen now.
        /// </summary>
        public static void Run(InspectorProperty property, Action action) {
            property.Tree.DelayActionUntilRepaint(action);
            InternalEditorUtility.RepaintAllViews();
        }

        // A member picked: one a property writes, or one a branch follows; a branch's step of its own with no member is Branch Here.
        private sealed class Pick {
            public readonly PropertyInfo Member;
            public readonly bool IsBranch;

            public Pick(PropertyInfo member, bool isBranch) {
                Member = member;
                IsBranch = isBranch;
            }
        }
    }
}