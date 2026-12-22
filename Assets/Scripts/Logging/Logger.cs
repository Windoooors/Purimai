using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Serilog;
using UnityEngine;

namespace Logging
{
    public static class Logger
    {
        private const int RetainedDays = 7;

        private const string OutputTemplate =
            "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff}] [{Level:u3}] [{Source}] {Message:lj}{NewLine}{Exception}";

        private static readonly object InitLock = new();
        private static bool _initialized;
        private static bool _hooksRegistered;
        private static string _logDirectory;

        public static string LogDirectory
        {
            get
            {
                EnsureInitialized();
                return _logDirectory;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeOnLoad()
        {
            EnsureInitialized();
            RegisterExceptionHooks();
            LogSessionHeader();
        }

        public static void LogInfo(string message,
            [CallerFilePath] string filePath = "",
            [CallerMemberName] string memberName = "")
        {
            EnsureInitialized();
            Log.ForContext("Source", FormatSource(filePath, memberName)).Information("{Message}", message);
        }

        public static void LogWarning(string message,
            [CallerFilePath] string filePath = "",
            [CallerMemberName] string memberName = "")
        {
            EnsureInitialized();
            Log.ForContext("Source", FormatSource(filePath, memberName)).Warning("{Message}", message);
        }

        public static void LogError(string message,
            [CallerFilePath] string filePath = "",
            [CallerMemberName] string memberName = "")
        {
            EnsureInitialized();
            Log.ForContext("Source", FormatSource(filePath, memberName)).Error("{Message}", message);
        }

        public static void LogException(Exception exception, string message = null,
            [CallerFilePath] string filePath = "",
            [CallerMemberName] string memberName = "")
        {
            EnsureInitialized();
            var context = Log.ForContext("Source", FormatSource(filePath, memberName));
            if (string.IsNullOrEmpty(message))
                context.Error(exception, "Unhandled exception");
            else
                context.Error(exception, "{Message}", message);
        }

        public static void Flush()
        {
            lock (InitLock)
            {
                if (!_initialized)
                    return;

                Log.CloseAndFlush();
                ConfigureLogger();
            }
        }

        private static void EnsureInitialized()
        {
            if (_initialized)
                return;

            lock (InitLock)
            {
                if (_initialized)
                    return;

                _logDirectory = Path.Combine(Application.persistentDataPath, "Logs");
                Directory.CreateDirectory(_logDirectory);
                ConfigureLogger();
                _initialized = true;
            }
        }

        private static void ConfigureLogger()
        {
            var logFilePath = Path.Combine(_logDirectory, "purimai-.log");
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.File(
                    path: logFilePath,
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: RetainedDays,
                    shared: true,
                    flushToDiskInterval: TimeSpan.FromSeconds(1),
                    outputTemplate: OutputTemplate)
                .CreateLogger();
        }

        private static void RegisterExceptionHooks()
        {
            lock (InitLock)
            {
                if (_hooksRegistered)
                    return;

                _hooksRegistered = true;
            }

            Application.quitting += Shutdown;

#if !UNITY_EDITOR
            Application.logMessageReceivedThreaded += OnUnityLogMessageReceived;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
#endif
        }

        private static void Shutdown()
        {
#if !UNITY_EDITOR
            Application.logMessageReceivedThreaded -= OnUnityLogMessageReceived;
            AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
            TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
#endif
            Application.quitting -= Shutdown;

            lock (InitLock)
            {
                if (!_initialized)
                    return;

                Log.ForContext("Source", "Lifecycle").Information("Session ended.");
                Log.CloseAndFlush();
                _initialized = false;
                _hooksRegistered = false;
            }
        }

        private static void LogSessionHeader()
        {
            Log.ForContext("Source", "Lifecycle").Information(
                "Session started | Version={Version} | Platform={Platform} | Unity={UnityVersion}",
                Application.version,
                Application.platform,
                Application.unityVersion);
        }

#if !UNITY_EDITOR
        private static void OnUnityLogMessageReceived(string condition, string stackTrace, LogType type)
        {
            if (type is not (LogType.Exception or LogType.Error or LogType.Assert))
                return;

            var context = Log.ForContext("Source", $"Unity:{type}");
            if (string.IsNullOrWhiteSpace(stackTrace))
                context.Error("{Condition}", condition);
            else
                context.Error("{Condition}{NewLine}{StackTrace}", condition, Environment.NewLine, stackTrace.TrimEnd());
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs args)
        {
            var context = Log.ForContext("Source", "AppDomain:UnhandledException");
            if (args.ExceptionObject is Exception exception)
                context.Fatal(exception, "Unhandled AppDomain exception (IsTerminating={IsTerminating})", args.IsTerminating);
            else
                context.Fatal("Unhandled non-CLR exception (IsTerminating={IsTerminating}): {ExceptionObject}",
                    args.IsTerminating, args.ExceptionObject);

            if (args.IsTerminating)
                Log.CloseAndFlush();
        }

        private static void OnUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs args)
        {
            Log.ForContext("Source", "TaskScheduler:UnobservedTaskException")
                .Error(args.Exception, "Unobserved task exception");
        }
#endif

        private static string FormatSource(string filePath, string memberName)
        {
            var className = string.IsNullOrEmpty(filePath)
                ? "Unknown"
                : Path.GetFileNameWithoutExtension(filePath);
            return string.IsNullOrEmpty(memberName) ? className : $"{className}->{memberName}";
        }
    }
}
