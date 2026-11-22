// AOT workarounds for BATTLETECH on netrecomp (no Reflection.Emit at run time).
// Hooked in at lift time with netrecomp's --mod. Behaviour is the game's own; only how
// the work is done changes. C# 5 (built with the .NET Framework csc).
using System;
using System.Reflection;

namespace BattleTechAot
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ReplaceAttribute : Attribute { public ReplaceAttribute(string target) { } }

    // fastJSON builds constructors, getters and setters with DynamicMethod/ILGenerator.
    // The same jobs through plain reflection, which netrecomp answers from its class records.
    public static class FastJson
    {
        [Replace("fastJSON.Reflection::FastCreateInstance")]
        public static object FastCreateInstance(fastJSON.Reflection self, Type objtype)
        {
            try { return Activator.CreateInstance(objtype, true); }
            catch (Exception e)
            {
                throw new Exception("Failed to fast create instance for type '" + objtype.FullName + "'", e);
            }
        }

        // Setters return the target: for a struct, the boxed copy that was changed.
        [Replace("fastJSON.Reflection::CreateSetField")]
        public static fastJSON.Reflection.GenericSetter CreateSetField(Type type, FieldInfo f)
        {
            return delegate (object target, object value) { f.SetValue(target, value); return target; };
        }

        [Replace("fastJSON.Reflection::CreateSetMethod")]
        public static fastJSON.Reflection.GenericSetter CreateSetMethod(Type type, PropertyInfo p)
        {
            MethodInfo set = p.GetSetMethod();
            if (set == null) return null;
            return delegate (object target, object value) { set.Invoke(target, new object[] { value }); return target; };
        }

        [Replace("fastJSON.Reflection::CreateGetField")]
        public static fastJSON.Reflection.GenericGetter CreateGetField(Type type, FieldInfo f)
        {
            return delegate (object obj) { return f.GetValue(obj); };
        }

        [Replace("fastJSON.Reflection::CreateGetMethod")]
        public static fastJSON.Reflection.GenericGetter CreateGetMethod(Type type, PropertyInfo p)
        {
            MethodInfo get = p.GetGetMethod();
            if (get == null) return null;
            return delegate (object obj) { return get.Invoke(obj, null); };
        }
    }
}

namespace BattleTechAot
{
    using System.Collections;
    using System.Collections.Generic;
    using System.Data;
    using System.Globalization;
    using Dapper;

    // Dapper (MetadataDatabase over SQLite) emits a row reader per result type and a
    // parameter writer per argument type. These do the same with reflection, using Dapper's
    // own type map (column-name matching) and list expansion.
    public static class DapperAot
    {
        static object Conv(object v, Type t)
        {
            Type u = Nullable.GetUnderlyingType(t) ?? t;
            if (u.IsInstanceOfType(v)) return v;
            if (u.IsEnum)
                return v is string ? Enum.Parse(u, (string)v, true) : Enum.ToObject(u, Convert.ChangeType(v, Enum.GetUnderlyingType(u), CultureInfo.InvariantCulture));
            if (u == typeof(Guid)) return v is byte[] ? new Guid((byte[])v) : new Guid(v.ToString());
            return Convert.ChangeType(v, u, CultureInfo.InvariantCulture);
        }

        [Replace("Dapper.SqlMapper::GetTypeDeserializerImpl")]
        public static Func<IDataReader, object> GetTypeDeserializerImpl(Type type, IDataReader reader, int startBound, int length, bool returnNullIfFirstMissing)
        {
            if (length == -1) length = reader.FieldCount - startBound;
            if (reader.FieldCount <= startBound) throw SqlMapper.MultiMapException(reader);
            SqlMapper.ITypeMap map = SqlMapper.GetTypeMap(type);
            var members = new SqlMapper.IMemberMap[length];
            for (int i = 0; i < length; i++) members[i] = map.GetMember(reader.GetName(startBound + i));
            // ponytail: default constructor only; Dapper's constructor-mapped records aren't used by the game
            return delegate (IDataReader r)
            {
                if (returnNullIfFirstMissing && r.IsDBNull(startBound)) return null;
                object o = Activator.CreateInstance(type, true);
                for (int i = 0; i < length; i++)
                {
                    SqlMapper.IMemberMap m = members[i];
                    if (m == null) continue;
                    object v = r.GetValue(startBound + i);
                    if (v == null || v is DBNull) continue;
                    v = Conv(v, m.MemberType);
                    if (m.Property != null) m.Property.GetSetMethod(true).Invoke(o, new object[] { v });
                    else if (m.Field != null) m.Field.SetValue(o, v);
                }
                return o;
            };
        }

        [Replace("Dapper.SqlMapper::CreateParamInfoGenerator")]
        public static Action<IDbCommand, object> CreateParamInfoGenerator(SqlMapper.Identity identity, bool checkForDuplicates, bool removeUnused, IList<SqlMapper.LiteralToken> literals)
        {
            Type pt = identity.parametersType;
            var props = new List<PropertyInfo>();
            foreach (PropertyInfo p in pt.GetProperties())
                if (p.GetIndexParameters().Length == 0) props.Add(p);
            IEnumerable<PropertyInfo> use = props;
            if (removeUnused && identity.commandType.GetValueOrDefault(CommandType.Text) == CommandType.Text && !SqlMapper.smellsLikeOleDb.IsMatch(identity.sql))
                use = SqlMapper.FilterParameters(props, identity.sql);
            var list = new List<PropertyInfo>(use);
            return delegate (IDbCommand cmd, object arg)
            {
                foreach (PropertyInfo p in list)
                {
                    object v = p.GetValue(arg, null);
                    if (v is IEnumerable && !(v is string) && !(v is byte[])) { SqlMapper.PackListParameters(cmd, p.Name, v); continue; }
                    if (checkForDuplicates && cmd.Parameters.Contains(p.Name)) continue;
                    IDbDataParameter dp = cmd.CreateParameter();
                    dp.ParameterName = p.Name;
                    dp.Direction = ParameterDirection.Input;
                    dp.Value = v == null ? DBNull.Value : v is Enum ? Convert.ChangeType(v, Enum.GetUnderlyingType(v.GetType()), CultureInfo.InvariantCulture) : v;
                    cmd.Parameters.Add(dp);
                }
                if (literals.Count == 0) return;
                string sql = cmd.CommandText;
                foreach (SqlMapper.LiteralToken t in literals)
                {
                    PropertyInfo p = pt.GetProperty(t.Member, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                    if (p != null) sql = sql.Replace(t.Token, SqlMapper.Format(p.GetValue(arg, null)));
                }
                cmd.CommandText = sql;
            };
        }
    }
}

namespace BattleTechAot
{
    // WwiseManager turns audio enums into ints/uints with a DynamicMethod per enum type.
    public static class WwiseAot
    {
        [Replace("WwiseManager::CreateFromEnumConverter")]
        public static Func<TEnum, TResult> CreateFromEnumConverter<TEnum, TResult>() where TEnum : struct where TResult : struct
        {
            return delegate (TEnum e) { return (TResult)Convert.ChangeType(e, typeof(TResult), System.Globalization.CultureInfo.InvariantCulture); };
        }
    }
}

namespace BattleTechAot
{
    using System.Reflection;
    using Vexe.Extensions;

    // Vexe FastReflection (the save serializer's member access) emits a DynamicMethod per
    // member. Reflection does the same work; the delegates keep its signatures.
    // ponytail: no caching beyond the game's own; slower per call than the emitted IL.
    public static class FastReflectionAot
    {
        static object Arg<T>(T v) { return v; }

        // Runtime-generics gap: MakeGenericMethod(T) on Enumerable.ToList/ToArray runs the shared
        // object instance, so a List<object> or object[] arrives for a List<X> / X[] member.
        // Copy it into the member's own collection type (which the game compiles).
        public static object Coerce(object v, Type t)
        {
            if (v == null || t.IsInstanceOfType(v) || !(v is System.Collections.IEnumerable) || v is string) return v;
            var items = new System.Collections.Generic.List<object>();
            foreach (object o in (System.Collections.IEnumerable)v) items.Add(o);
            if (t.IsArray)
            {
                Array a = Array.CreateInstance(t.GetElementType(), items.Count);
                for (int i = 0; i < items.Count; i++) a.SetValue(items[i], i);
                return a;
            }
            var list = Activator.CreateInstance(t) as System.Collections.IList;
            if (list == null) return v;
            foreach (object o in items) list.Add(o);
            return list;
        }

        [Replace("Vexe.Extensions.FastReflection::DelegateForCtor")]
        public static CtorInvoker<T> DelegateForCtor<T>(Type type, Type[] paramTypes)
        {
            ConstructorInfo c = paramTypes.Length == 0 && type.IsValueType ? null
                : type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, paramTypes, null);
            return delegate (object[] a) { return (T)(c == null ? Activator.CreateInstance(type, true) : c.Invoke(a)); };
        }

        [Replace("Vexe.Extensions.FastReflection::DelegateForGet")]
        public static MemberGetter<TTarget, TReturn> PropGet<TTarget, TReturn>(PropertyInfo p)
        {
            MethodInfo g = p.GetGetMethod(true);
            return delegate (TTarget t) { return (TReturn)g.Invoke(g.IsStatic ? null : Arg(t), null); };
        }

        [Replace("Vexe.Extensions.FastReflection::DelegateForSet")]
        public static MemberSetter<TTarget, TValue> PropSet<TTarget, TValue>(PropertyInfo p)
        {
            if (!p.CanWrite) p = p.GetAccessors(true)[0].GetBaseDefinition().DeclaringType.GetProperty(p.Name);
            MethodInfo s = p.GetSetMethod(true);
            return delegate (ref TTarget t, TValue v)
            {
                object box = s.IsStatic ? null : Arg(t);
                s.Invoke(box, new object[] { Coerce(v, p.PropertyType) });
                if (box != null && typeof(TTarget).IsValueType) t = (TTarget)box;
            };
        }

        [Replace("Vexe.Extensions.FastReflection::DelegateForGet")]
        public static MemberGetter<TTarget, TReturn> FieldGet<TTarget, TReturn>(FieldInfo f)
        {
            return delegate (TTarget t) { return (TReturn)f.GetValue(f.IsStatic ? null : Arg(t)); };
        }

        [Replace("Vexe.Extensions.FastReflection::DelegateForSet")]
        public static MemberSetter<TTarget, TValue> FieldSet<TTarget, TValue>(FieldInfo f)
        {
            return delegate (ref TTarget t, TValue v)
            {
                object box = f.IsStatic ? null : Arg(t);
                f.SetValue(box, Coerce(v, f.FieldType));
                if (box != null && typeof(TTarget).IsValueType) t = (TTarget)box;
            };
        }

        [Replace("Vexe.Extensions.FastReflection::DelegateForCall")]
        public static MethodCaller<TTarget, TReturn> DelegateForCall<TTarget, TReturn>(MethodInfo m)
        {
            return delegate (TTarget t, object[] a) { object r = m.Invoke(m.IsStatic ? null : Arg(t), a); return r == null ? default(TReturn) : (TReturn)r; };
        }
    }
}

namespace BattleTechAot
{
    using System.Reflection;
    using UnityEngine.Events;

    // UnityEvent listeners with an Object argument: Unity builds CachedInvokableCall<T> for the
    // argument's exact type (GameObject, Transform, ...) by MakeGenericType. This invokes the
    // listener through reflection instead, with the same cached-argument behaviour.
    public sealed class ReflectedObjectCall : BaseInvokableCall
    {
        readonly UnityEngine.Object target; readonly MethodInfo method; readonly object[] arg;
        public ReflectedObjectCall(UnityEngine.Object target, MethodInfo method, UnityEngine.Object argument) : base(target, method)
        {
            this.target = target; this.method = method; arg = new object[] { argument };
        }
        public override void Invoke(object[] args) { if (target != null) method.Invoke(target, arg); }
        public override bool Find(object targetObj, MethodInfo m) { return ReferenceEquals(target, targetObj) && method.Equals(m); }
    }

    public static class UnityEventAot
    {
        [Replace("UnityEngine.Events.PersistentCall::GetObjectCall")]
        public static BaseInvokableCall GetObjectCall(UnityEngine.Object target, MethodInfo method, ArgumentCache arguments)
        {
            Type type = typeof(UnityEngine.Object);
            if (!string.IsNullOrEmpty(arguments.unityObjectArgumentAssemblyTypeName))
                type = Type.GetType(arguments.unityObjectArgumentAssemblyTypeName, false) ?? typeof(UnityEngine.Object);
            UnityEngine.Object o = arguments.unityObjectArgument;
            if (o != null && !type.IsAssignableFrom(o.GetType())) o = null;
            return new ReflectedObjectCall(target, method, o);
        }
    }
}

namespace BattleTechAot
{
    using System.Collections.Generic;
    using BattleTech;

    // No network. The game reaches AWS S3 (save reject list, uploads); the SDK spins without
    // its endpoint resources. These make S3 behave as unreachable: the reject list comes from
    // the copy the game ships, uploads report failure, downloads and listings never answer.
    public static class Offline
    {
        [Replace("BattleTech.Save.SaveGameStructure.SaveRejectListManager::LoadRejectListFromS3")]
        public static void LoadRejectListFromS3(BattleTech.Save.SaveGameStructure.SaveRejectListManager self) { self.LoadRejectListFromFile(); }

        [Replace("BattleTech.S3Manager::PostBytes")]
        public static void PostBytes(BattleTech.S3Manager self, byte[] bytes, string fileName, BattleTech.S3Manager.PostHandler callback) { if (callback != null) callback(false); }

        [Replace("BattleTech.S3Manager::GetObjectDirect")]
        public static void GetObjectDirect(BattleTech.S3Manager self, string bucket, string key, Action<byte[]> cb) { }

        [Replace("BattleTech.S3Manager::GetObject")]
        public static void GetObject(BattleTech.S3Manager self, string key, Action<byte[]> cb) { }

        [Replace("BattleTech.S3Manager::ListActiveBucket")]
        public static void ListActiveBucket(BattleTech.S3Manager self, string prefix, Action<List<string>> cb) { }
    }
}

namespace BattleTechAot
{
    using System.Collections.Generic;
    using Dapper;

    public static class DapperHandlers
    {
        // Dapper also stores each handler in TypeHandlerCache<T> (via MakeGenericType) for its
        // emitted readers to load; the reflection readers above don't use it, so only the
        // dictionary is kept.
        [Replace("Dapper.SqlMapper::AddTypeHandlerImpl")]
        public static void AddTypeHandlerImpl(Type type, SqlMapper.ITypeHandler handler, bool clone)
        {
            if (type == null) throw new ArgumentNullException("type");
            Type nullable = null;
            if (type.IsValueType)
            {
                Type u = Nullable.GetUnderlyingType(type);
                if (u == null) { try { nullable = typeof(Nullable<>).MakeGenericType(type); } catch (NotSupportedException) { } }
                else { nullable = type; type = u; }
            }
            Dictionary<Type, SqlMapper.ITypeHandler> d = SqlMapper.typeHandlers;
            SqlMapper.ITypeHandler old;
            if (d.TryGetValue(type, out old) && handler == old) return;
            var d2 = clone ? new Dictionary<Type, SqlMapper.ITypeHandler>(d) : d;
            if (handler == null) { d2.Remove(type); if (nullable != null) d2.Remove(nullable); }
            else { d2[type] = handler; if (nullable != null) d2[nullable] = handler; }
            SqlMapper.typeHandlers = d2;
        }
    }
}

namespace BattleTechAot
{
    using System.Collections;
    using System.IO;
    using BattleTech;
    using BattleTech.Save.Core;

    // No Steam: the game's "cloud" save location (Steam Remote Storage) becomes a plain folder
    // under persistentDataPath (NR_DATA_DIR in test runs), read and written with the game's own
    // standalone file operations. Nothing reaches the player's Steam Cloud files.
    public static class NoSteamCloud
    {
        [Postfix("BattleTech.Save.Core.WriteLocation::.ctor")]
        public static void WriteLocationCtor(WriteLocation self, string rootPath, bool usePlatform)
        {
            if (!self.usePlatform) return;
            self.usePlatform = false;
            self.fileOperations = new StandaloneFileOperations();
            if (!Path.IsPathRooted(rootPath)) self.rootPath = Path.Combine(Path.Combine(UnityEngine.Application.persistentDataPath, "cloud"), rootPath);
        }

        // "Unable to initialize Steam API" popup (its only button quits): not shown.
        [Replace("BattleTech.UnityGameInstance::DisplayPlatformInitError")]
        public static IEnumerator DisplayPlatformInitError(UnityGameInstance self, string header, string body)
        {
            UnityEngine.Debug.Log("netrecomp: running without Steam (" + header + ")");
            return new object[0].GetEnumerator();
        }
    }
}

namespace BattleTechAot
{
    using BattleTech.Network.Services;
    using BattleTech.Common.Events;
    using BattleTech.Common.Models;

    // Analytics: nothing is reported (no network; it also reads the Steam user id, which
    // throws without Steam and aborted UnityGameInstance.Awake).
    public static class NoAnalytics
    {
        [Replace("BattleTech.Network.Services.BattleTechAnalyticsAPI::ReportEvent")]
        public static void ReportEvent(BattleTechAnalyticsAPI self, AnalyticsEventInfo info, bool post) { }
    }
}

namespace BattleTechAot
{
    using System.Reflection;

    // The built-in mod loader calls Harmony's PatchAll on Assembly-CSharp, which holds no
    // [HarmonyPatch] classes; Harmony still sets itself up with Reflection.Emit and throws,
    // and the loader then never finishes (game constants stay unloaded). With nothing to patch
    // PatchAll is a no-op; real patches can't be applied without run-time code generation.
    public static class HarmonyAot
    {
        // HarmonyInstance's constructor re-patches older Harmony copies (there are none) with Emit.
        [Replace("Harmony.Tools.SelfPatching::PatchOldHarmonyMethods")]
        public static void PatchOldHarmonyMethods() { }

        [Replace("Harmony.HarmonyInstance::PatchAll")]
        public static void PatchAll(Harmony.HarmonyInstance self, Assembly assembly)
        {
            foreach (Type t in assembly.GetTypes())
                foreach (object a in t.GetCustomAttributes(false))
                    if (a.GetType().Name == "HarmonyPatch")
                        throw new NotSupportedException("Harmony patches need run-time code generation (" + t.FullName + ")");
        }
    }
}
