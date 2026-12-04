using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.RegularExpressions;

namespace RiseOn.Transitions {
    /// <summary>
    /// Finds the public properties transitions reach by name, and binds their access to one object: those a property writes, with a public get and set, and those a branch follows, with a public get and an object as value.<br/>
    /// A public declaration in a derived class or interface hides the same name in its base types, while non-public members do not hide it from outside code.<br/>
    /// An override of only one accessor resolves to the property it overrides, and two interfaces declaring the name, neither hiding the other, reach neither.<br/>
    /// What a name alone does not reach, a cast does in C#; here it is named with the type declaring it, as <c>IA/Value</c>.
    /// </summary>
    internal static class MemberAccess {
        private const BindingFlags PropertyFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;

        /// <summary>The separator of the members of a path, such as <c>Root.Group</c>.</summary>
        public const char PathSeparator = '.';

        /// <summary>The separator between the type declaring a property and its name, such as <c>IA/Value</c>.</summary>
        public const char DeclaringSeparator = '/';

        /// <summary>
        /// The property of <paramref name="type"/> named <paramref name="id"/>, or null when not exactly one has a public get and set.
        /// </summary>
        public static PropertyInfo Find(Type type, string id) {
            return Find(type, id, IsWritable);
        }

        /// <summary>
        /// The property of <paramref name="type"/> named <paramref name="id"/> a branch can follow, or null when not exactly one can.
        /// </summary>
        public static PropertyInfo FindReadable(Type type, string id) {
            return Find(type, id, IsReadable);
        }

        /// <summary>
        /// The properties a branch follows from <paramref name="type"/> along <paramref name="path"/>, one per member, or null when one is missing.
        /// </summary>
        public static PropertyInfo[] FindPath(Type type, string path) {
            if (string.IsNullOrEmpty(path)) return null;

            var names = path.Split(PathSeparator);
            var hops = new PropertyInfo[names.Length];
            for (var i = 0; i < names.Length; i++) {
                hops[i] = FindReadable(type, names[i]);
                if (hops[i] == null) return null;

                type = hops[i].PropertyType;
            }

            return hops;
        }

        /// <summary>
        /// How a node names <paramref name="property"/> on <paramref name="type"/>: its name when that alone reaches it, as in C#, or else with the type declaring it.
        /// </summary>
        public static string GetId(Type type, PropertyInfo property) {
            var reached = Find(type, property.Name, IsPlain);
            if (reached != null && IsSameMember(reached, property)) return property.Name;

            return $"{GetDeclaringName(property.DeclaringType)}{DeclaringSeparator}{property.Name}";

            static bool IsSameMember(PropertyInfo a, PropertyInfo b) {
                return IsSameMethod(a.GetGetMethod(), b.GetGetMethod()) || IsSameMethod(a.GetSetMethod(), b.GetSetMethod());
            }

            static bool IsSameMethod(MethodInfo a, MethodInfo b) {
                return a != null && b != null && a.GetBaseDefinition() == b.GetBaseDefinition();
            }
        }

        /// <summary>
        /// A node's name as the Inspector shows it, written as C# writes a member of an interface: <c>IA.Value</c> for <c>IA/Value</c>, or <c>None</c> when no member or path is selected.
        /// </summary>
        public static string GetDisplayName(string id, Type type = null) {
            if (string.IsNullOrEmpty(id)) return "None";

            if (type == null) return Regex.Replace(id, @"(?:[\w]+:)+", string.Empty).Replace(DeclaringSeparator, '.');

            var names = id.Split(PathSeparator);
            for (var i = 0; i < names.Length; i++) {
                var memberId = names[i];
                var shortName = GetDisplayName(memberId);
                var matches = List(type).Concat(ListReadable(type)).Select(member => GetId(type, member)).Distinct();
                names[i] = matches.Count(candidate => GetDisplayName(candidate) == shortName) > 1 ? GetFullName(memberId) : shortName;
                var found = Find(type, memberId) ?? FindReadable(type, memberId);
                if (found == null) break;

                type = found.PropertyType;
            }

            return string.Join(PathSeparator.ToString(), names);
        }

        public static string GetFullName(string id, Type type = null) {
            if (type == null) return id.Replace(':', '.').Replace(DeclaringSeparator, '.');

            var names = id.Split(PathSeparator);
            for (var i = 0; i < names.Length; i++) {
                var found = Find(type, names[i]) ?? FindReadable(type, names[i]);
                names[i] = found == null ? GetFullName(names[i]) : $"{found.DeclaringType.FullName}.{found.Name}";
                if (found == null) break;

                type = found.PropertyType;
            }

            return string.Join(PathSeparator.ToString(), names);
        }

        /// <summary>
        /// How a branch names the properties <paramref name="hops"/> it follows from <paramref name="type"/>, such as <c>Root.Group</c>.
        /// </summary>
        public static string GetPathId(Type type, IEnumerable<PropertyInfo> hops) {
            var ids = new List<string>();
            foreach (var hop in hops) {
                ids.Add(GetId(type, hop));
                type = hop.PropertyType;
            }

            return string.Join(PathSeparator.ToString(), ids);
        }

        /// <summary>
        /// The method that runs when <paramref name="property"/> is written on an object of <paramref name="type"/>, one for an override and what it overrides, and for an interface's property and what implements it: two properties write the same member when they run the same method.
        /// </summary>
        public static MethodInfo FindWriter(Type type, PropertyInfo property) {
            var setter = property.GetSetMethod();
            if (property.DeclaringType.IsInterface) {
                var map = type.GetInterfaceMap(property.DeclaringType);
                setter = map.TargetMethods[Array.IndexOf(map.InterfaceMethods, setter)];
            }

            return setter.GetBaseDefinition();
        }

        /// <summary>
        /// The access to <paramref name="property"/> on <paramref name="target"/>: delegates bound to a Unity object, delegates taking the object on each call for any other, holding nothing of it, so it can still be collected.
        /// </summary>
        public static IMemberAccess<V> Bind<T, V>(T target, PropertyInfo property) where T : class {
            return target is UnityEngine.Object ? new PropertyAccess<V>(target, property) : new OpenAccess<T, V>(property);
        }

        /// <summary>
        /// Reads a reference property without constructing generic types: a covariant delegate for Unity objects, cached reflection for other objects.
        /// </summary>
        public static Func<object, object> BindReadable(object target, PropertyInfo property) {
            if (target is not UnityEngine.Object) return property.GetValue;

            var getter = (Func<object>)Delegate.CreateDelegate(typeof(Func<object>), target, property.GetGetMethod());
            return _ => getter();
        }

        /// <summary>
        /// Every property of <paramref name="type"/> with a public get and set, one per name, or per interface declaring it.
        /// </summary>
        public static IEnumerable<PropertyInfo> List(Type type) {
            return List(type, IsWritable);
        }

        /// <summary>
        /// Every property of <paramref name="type"/> a branch can follow, one per name, or per interface declaring it: a public get and an object as value, not a string, an array or a delegate, which hold nothing to write.
        /// </summary>
        public static IEnumerable<PropertyInfo> ListReadable(Type type) {
            return List(type, IsReadable);
        }

        /// <summary>
        /// How a node names the one property <paramref name="member"/> reads on its parameter, such as <c>group => group.alpha</c>, or <c>IA/Value</c> for <c>target => ((IA)target).Value</c> when <c>Value</c> alone does not reach that one.
        /// </summary>
        public static string GetName(LambdaExpression member) {
            var path = GetPath(member);
            if (path.IndexOf(PathSeparator) < 0) return path;

            throw new ArgumentException($"Expected one property of the target, such as target => target.alpha, but got {member}; reach another object with a branch.", nameof(member));
        }

        /// <summary>
        /// How a branch names the properties <paramref name="path"/> reads from its parameter, such as <c>Root.Group</c> for <c>page => page.Root.Group</c>.
        /// </summary>
        public static string GetPath(LambdaExpression path) {
            var names = new List<string>();
            var body = Unwrap(path.Body);
            while (body is MemberExpression { Member: PropertyInfo property } access) {
                body = Unwrap(access.Expression);
                names.Add(body == null ? property.Name : GetId(body.Type, property));
            }

            if (names.Count == 0 || body is not ParameterExpression) {
                throw new ArgumentException($"Expected properties of the target, such as target => target.alpha, but got {path}.", nameof(path));
            }

            names.Reverse();
            return string.Join(PathSeparator.ToString(), names);

            static Expression Unwrap(Expression expression) {
                return expression is UnaryExpression { NodeType: ExpressionType.Convert } convert ? convert.Operand : expression;
            }
        }

        private static PropertyInfo Find(Type type, string id, Func<PropertyInfo, bool> isUsable) {
            if (string.IsNullOrEmpty(id)) return null;

            var separator = id.IndexOf(DeclaringSeparator);
            var name = id.Substring(separator + 1);
            if (separator >= 0) {
                var declaring = id.Substring(0, separator);
                var matches = ListCastTypes(type)
                    .Where(candidate => GetDeclaringName(candidate) == declaring || GetDeclaringName(candidate, false) == declaring)
                    .SelectMany(candidate => candidate.GetProperties(PropertyFlags))
                    .Where(property => property.Name == name && isUsable(property))
                    .Take(2).ToArray();
                return matches.Length == 1 ? matches[0] : null;
            }

            if (type.IsInterface && List(type, IsPlain).Count(property => property.Name == name) > 1) return null;

            return List(type, isUsable).FirstOrDefault(property => property.Name == name);

            // What a cast reaches from type: itself, its base classes, and its interfaces.
            static IEnumerable<Type> ListCastTypes(Type type) {
                for (var current = type; current != null; current = current.BaseType) yield return current;
                foreach (var contract in type.GetInterfaces()) yield return contract;
            }
        }

        // Colons keep namespace qualifiers separate from path separators.
        private static string GetDeclaringName(Type type, bool qualified = true) {
            if (type.IsGenericParameter) return type.Name;

            return Format(type, type.GetGenericArguments(), qualified);

            static string Format(Type type, Type[] arguments, bool qualified) {
                var declaring = type.DeclaringType;
                var inherited = declaring == null ? 0 : declaring.GetGenericArguments().Length;
                var prefix = !qualified ? string.Empty : declaring != null ? Format(declaring, arguments, true) + "+" : string.IsNullOrEmpty(type.Namespace) ? string.Empty : type.Namespace.Replace('.', ':') + ":";
                var arity = type.Name.IndexOf('`');
                var name = arity < 0 ? type.Name : type.Name.Substring(0, arity);
                var count = type.GetGenericArguments().Length - inherited;
                if (count == 0) return prefix + name;

                return $"{prefix}{name}<{string.Join(",", arguments.Skip(inherited).Take(count).Select(argument => GetDeclaringName(argument, qualified)))}>";
            }
        }

        private static IEnumerable<PropertyInfo> List(Type type, Func<PropertyInfo, bool> isUsable) {
            var declarations = ListTypes(type)
                .SelectMany(declaring => declaring.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                .ToArray();
            return declarations.OfType<PropertyInfo>()
                .Where(property => property.GetAccessors().All(accessor => !accessor.IsStatic) && isUsable(property))
                .Where(property => !declarations.Any(member => member.Name == property.Name
                    && member.DeclaringType != property.DeclaringType
                    && IsDeclaredDescendant(member.DeclaringType, property.DeclaringType)
                    && !IsUnusableOverride(member, isUsable)));

            static bool IsDeclaredDescendant(Type type, Type ancestor) {
                if (ancestor.IsInterface) return type.GetInterfaces().Contains(ancestor);

                for (var current = type.BaseType; current != null; current = current.BaseType) {
                    if (current == ancestor) return true;
                }

                return false;
            }

            static IEnumerable<Type> ListTypes(Type type) {
                if (type.IsInterface) return type.GetInterfaces().Prepend(type);

                var types = new List<Type>();
                for (var declaring = type; declaring != null; declaring = declaring.BaseType) types.Add(declaring);
                return types;
            }

            static bool IsUnusableOverride(MemberInfo member, Func<PropertyInfo, bool> isUsable) {
                var property = member as PropertyInfo;
                if (property == null || isUsable(property)) return false;

                var accessor = property.GetGetMethod() ?? property.GetSetMethod();
                return accessor != null && accessor.GetBaseDefinition().DeclaringType != accessor.DeclaringType;
            }
        }

        private static bool IsWritable(PropertyInfo property) {
            return IsPlain(property) && property.GetGetMethod() != null && property.GetSetMethod() != null;
        }

        private static bool IsReadable(PropertyInfo property) {
            if (!IsPlain(property) || property.GetGetMethod() == null) return false;

            var type = property.PropertyType;
            return !type.IsValueType && !type.IsPointer && !type.IsArray && type != typeof(string) && !typeof(Delegate).IsAssignableFrom(type);
        }

        private static bool IsPlain(PropertyInfo property) {
            return !property.PropertyType.IsByRef && property.GetIndexParameters().Length == 0 && !property.IsDefined(typeof(ObsoleteAttribute), true);
        }
    }
}