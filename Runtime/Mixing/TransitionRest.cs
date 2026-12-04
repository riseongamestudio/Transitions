using System;
using System.Linq.Expressions;

namespace RiseOn.Transitions {
    /// <summary>
    /// Changes the one rest value of a member and reapplies its current mix immediately.<br/>
    /// Once a transition has touched a member, change it for good through Set; a plain write is overwritten at the next write of the mix.<br/>
    /// Expressions reference only getters; the game must preserve these properties, for example with <c>[UnityEngine.Scripting.Preserve]</c> on each property or link.xml entries.
    /// </summary>
    public static class TransitionRest {
        /// <summary>
        /// Sets the shared rest value of <paramref name="member"/> on <paramref name="target"/> and writes its current mix immediately.<br/>
        /// Creates the rest entry if none exists; without contributions, the member is set to <paramref name="value"/>.<br/>
        /// The expression names one public property with a public getter and setter, such as <c>group => group.alpha</c>.
        /// </summary>
        public static void Set<T, V>(T target, Expression<Func<T, V>> member, V value) where T : class {
            TransitionMixer.Run((target, member, value), static state => {
                var (target, member, value) = state;
                if (target == null) throw new ArgumentNullException(nameof(target));
    
                var property = MemberAccess.Find(typeof(T), MemberAccess.GetName(member));
                if (property == null || property.PropertyType != typeof(V)) throw new ArgumentException("Expected one public property with a public get and set of the requested value type.", nameof(member));
    
                TransitionMixer.GetProperty<T, V>(target, property).SetRest(target, value);
            });
        }

        /// <summary>
        /// Gets the shared rest value of <paramref name="member"/> on <paramref name="target"/> without creating an entry.<br/>
        /// Returns false and sets <paramref name="value"/> to its default when no rest entry exists or the target or property is missing.<br/>
        /// The expression names one public property, such as <c>group => group.alpha</c>.
        /// </summary>
        public static bool TryGet<T, V>(T target, Expression<Func<T, V>> member, out V value) where T : class {
            var property = MemberAccess.Find(typeof(T), MemberAccess.GetName(member));
            if (target != null && property != null && property.PropertyType == typeof(V)) return TransitionMixer.TryGetRest(target, property, out value);

            value = default;
            return false;
        }
    }
}