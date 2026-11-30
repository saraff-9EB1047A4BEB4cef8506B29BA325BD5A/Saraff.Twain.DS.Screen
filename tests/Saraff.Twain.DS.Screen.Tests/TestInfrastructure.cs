using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using Saraff.Twain.DS.Extensions;
using Saraff.Twain.DS.Screen.ComponentModel;

namespace Saraff.Twain.DS.Screen.Tests {

    internal sealed class FakeScreenService : IScreenService {
        public FakeScreenService() {
            this.Bounds = new Rectangle(0, 0, 640, 480);
            this.Resolution = 96f;
            this.IsOnline = true;
        }

        public Rectangle Bounds { get; set; }

        public float Resolution { get; set; }

        public bool IsOnline { get; set; }

        public RectangleF BoundsF => new RectangleF(
            this.Bounds.X / this.Resolution,
            this.Bounds.Y / this.Resolution,
            this.Bounds.Width / this.Resolution,
            this.Bounds.Height / this.Resolution);
    }

    internal sealed class NullLog : Extensions.ILog {
        public static readonly NullLog Instance = new NullLog();

        public void Write(Exception ex) {
        }

        public void Write(string message, LogLevel level = LogLevel.None) {
        }
    }

    internal sealed class TestInstanceFactory : IoC.IInstanceFactory {
        private readonly IDataSource _dataSource;
        private readonly IScreenService _screenService;
        private readonly Extensions.ILog _log;

        public TestInstanceFactory(IDataSource dataSource, IScreenService screenService, Extensions.ILog log) {
            this._dataSource = dataSource;
            this._screenService = screenService;
            this._log = log;
        }

        public object CreateInstance(Type type, params IoC.CtorCallback[] callbacks) {
            var _instance = Activator.CreateInstance(type, true);
            foreach(var _property in type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)) {
                if(!_property.CanWrite || _property.GetCustomAttribute<IoC.ServiceRequiredAttribute>() == null) {
                    continue;
                }

                object _value = null;
                if(_property.PropertyType.IsAssignableFrom(this._dataSource.GetType())) {
                    _value = this._dataSource;
                } else if(_property.PropertyType == typeof(IScreenService)) {
                    _value = this._screenService;
                } else if(_property.PropertyType == typeof(Extensions.ILog)) {
                    _value = this._log;
                } else if(_property.PropertyType == typeof(IoC.IInstanceFactory)) {
                    _value = this;
                }

                if(_value != null) {
                    _property.SetValue(_instance, _value, null);
                }
            }

            return _instance;
        }

        public T CreateInstance<T>(params IoC.CtorCallback[] callbacks) where T : class {
            return (T)this.CreateInstance(typeof(T), callbacks);
        }
    }

    internal static class TestDataSource {
        public static ScreenDataSource Create(FakeScreenService screen = null) {
            var _screen = screen ?? new FakeScreenService();
            var _dataSource = new ScreenDataSource {
                ScreenService = _screen,
                Log = NullLog.Instance
            };
            _dataSource.Factory = new TestInstanceFactory(_dataSource, _screen, NullLog.Instance);
            return _dataSource;
        }

        public static object GetNonPublicProperty(object instance, string name) {
            var _property = FindProperty(instance.GetType(), name);
            if(_property == null) {
                throw new MissingMemberException(instance.GetType().FullName, name);
            }
            return _property.GetValue(instance, null);
        }

        public static T GetNonPublicProperty<T>(object instance, string name) {
            return (T)GetNonPublicProperty(instance, name);
        }

        public static void SetNonPublicProperty(object instance, string name, object value) {
            var _property = FindProperty(instance.GetType(), name);
            if(_property == null) {
                throw new MissingMemberException(instance.GetType().FullName, name);
            }
            _property.SetValue(instance, value, null);
        }

        public static void SetNonPublicField(object instance, string name, object value) {
            var _field = FindField(instance.GetType(), name);
            if(_field == null) {
                throw new MissingFieldException(instance.GetType().FullName, name);
            }
            _field.SetValue(instance, value);
        }

        public static object GetNonPublicField(object instance, string name) {
            var _field = FindField(instance.GetType(), name);
            if(_field == null) {
                throw new MissingFieldException(instance.GetType().FullName, name);
            }
            return _field.GetValue(instance);
        }

        public static object InvokeNonPublic(object instance, string name, params object[] args) {
            var _method = FindMethod(instance.GetType(), name, args.Length);
            if(_method == null) {
                throw new MissingMethodException(instance.GetType().FullName, name);
            }
            return _method.Invoke(instance, args);
        }

        private static PropertyInfo FindProperty(Type type, string name) {
            for(var _type = type; _type != null; _type = _type.BaseType) {
                var _property = _type.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                if(_property != null) {
                    return _property;
                }
            }
            return null;
        }

        private static FieldInfo FindField(Type type, string name) {
            for(var _type = type; _type != null; _type = _type.BaseType) {
                var _field = _type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                if(_field != null) {
                    return _field;
                }
            }
            return null;
        }

        private static MethodInfo FindMethod(Type type, string name, int parameterCount) {
            for(var _type = type; _type != null; _type = _type.BaseType) {
                var _method = _type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .FirstOrDefault(m => m.Name == name && m.GetParameters().Length == parameterCount);
                if(_method != null) {
                    return _method;
                }
            }
            return null;
        }
    }
}

