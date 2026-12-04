using System;
using System.Collections.Generic;
using System.Reflection;
using Sirenix.OdinInspector;
using UnityEngine;

namespace RiseOn.Transitions {
    /// <summary>
    /// One public property of the target and the modifier contributing to its mix.<br/>
    /// All nodes writing that member share one rest value and mix their current relative changes.
    /// </summary>
    [Serializable]
    public sealed class TransitionProperty<T, V> : ITransitionNode<T>, IUntypedNode where T : class {
        // Picked when the property is added, and named by the Inspector's header.
        [SerializeField, HideInInspector]
        internal string member;

        [SerializeReference, Required]
        private ITransitionModifier<T, V> modifier;

        [NonSerialized] private string foundMember;
        [NonSerialized] private PropertyInfo found;
        [NonSerialized] private bool isFound;
        [NonSerialized] private bool isReported;
        [NonSerialized] private bool isModifierReported;

        public TransitionProperty() { }

        public TransitionProperty(string member, ITransitionModifier<T, V> modifier) {
            this.member = member;
            this.modifier = modifier;
        }

        public string Member => member;

        public ITransitionModifier<T, V> Modifier {
            get => modifier;
            set => modifier = value;
        }

        string IUntypedNode.Name => member;

        // The modifier is kept as it is: one set up for T works on any type deriving from T, its target type being contravariant.
        object IUntypedNode.Retarget(Type target) {
            var property = MemberAccess.Find(target, member);
            if (property == null || property.PropertyType != typeof(V)) return null;

            var modifierType = typeof(ITransitionModifier<,>).MakeGenericType(target, typeof(V));
            if (modifier != null && !modifierType.IsInstanceOfType(modifier)) return null;

            return Activator.CreateInstance(typeof(TransitionProperty<,>).MakeGenericType(target, typeof(V)), MemberAccess.GetId(target, property), modifier);
        }

        void IUntypedNode.Release(object target, object owner) {
            TransitionMixer.Release(owner, this, target);
        }

        void IUntypedNode.ReleaseAll(object owner) {
            TransitionMixer.ReleaseNode(owner, this);
        }

        void IUntypedNode.ListWrites(object target, ICollection<(object Instance, PropertyInfo Member)> writes) {
            var property = MemberAccess.Find(typeof(T), member);
            if (property != null && property.PropertyType == typeof(V)) writes.Add((target, property));
        }

        public void Apply(T target, float t, TransitionContext context) {
            var property = Find(this);
            if (property == null) return;

            // Even Apply(1) captures rest before the modifier is evaluated; T and V avoid building a type at runtime.
            var slot = TransitionMixer.GetProperty<T, V>(target, property);
            if (modifier == null && !isModifierReported) TransitionLog.Once(ref isModifierReported, $"The {typeof(T).Name}.{member} node has no modifier; its contribution is identity.");
            slot.Submit(target, this, context.Owner, modifier == null || t >= 1f ? default : modifier.Evaluate(t, target), context.Scope, context.Generation);

            // Resolve on T, as the Inspector and linker do.
            static PropertyInfo Find(TransitionProperty<T, V> node) {
                if (node.isFound && node.member == node.foundMember) return node.found;

                node.isFound = true;
                node.foundMember = node.member;
                node.found = MemberAccess.Find(typeof(T), node.member);
                if (node.found == null) {
                    if (!node.isReported) TransitionLog.Once(ref node.isReported, $"{typeof(T).Name} has no single public property \"{node.member}\" with a public get and set; it is skipped.");
                } else if (node.found.PropertyType != typeof(V)) {
                    if (!node.isReported) TransitionLog.Once(ref node.isReported, $"{typeof(T).Name}.{node.member} is {node.found.PropertyType.Name}, not {typeof(V).Name}; it is skipped.");
                    node.found = null;
                }

                return node.found;
            }
        }
    }
}