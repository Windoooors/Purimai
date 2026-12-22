package org.setchin.purimai.fileimport;

import android.app.Activity;
import android.content.ClipData;
import android.content.ContentResolver;
import android.content.Context;
import android.content.Intent;
import android.database.Cursor;
import android.net.Uri;
import android.os.Bundle;
import android.provider.OpenableColumns;
import android.util.Log;

import com.unity3d.player.UnityPlayer;
import com.unity3d.player.UnityPlayerActivity;

import org.json.JSONObject;

import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Set;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.concurrent.atomic.AtomicLong;

public class PurimaiFileImportActivity extends UnityPlayerActivity {
    private static final String TAG = "PurimaiFileImport";
    private static final String EXTRA_IMPORT_HANDLED = "org.setchin.purimai.EXTRA_IMPORT_HANDLED";
    private static final String UNITY_RECEIVER_OBJECT = "ImportReceiver";
    private static final String UNITY_RECEIVER_METHOD = "OnFileReceived";
    private static final int COPY_BUFFER_SIZE = 64 * 1024;

    private static final AtomicLong IMPORT_SEQ = new AtomicLong(0);
    private static final ExecutorService IMPORT_EXECUTOR = Executors.newSingleThreadExecutor(r -> {
        Thread thread = new Thread(r, "PurimaiFileImportWorker");
        thread.setDaemon(true);
        return thread;
    });

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        if (savedInstanceState == null) {
            handleIncomingIntent(getIntent());
        }
    }

    @Override
    protected void onNewIntent(Intent intent) {
        super.onNewIntent(intent);
        setIntent(intent);
        handleIncomingIntent(intent);
    }

    private void handleIncomingIntent(Intent intent) {
        if (intent == null) {
            return;
        }
        if ((intent.getFlags() & Intent.FLAG_ACTIVITY_LAUNCHED_FROM_HISTORY) != 0) {
            return;
        }
        if (intent.getBooleanExtra(EXTRA_IMPORT_HANDLED, false)) {
            return;
        }

        String action = intent.getAction();
        if (!Intent.ACTION_VIEW.equals(action)
                && !Intent.ACTION_SEND.equals(action)
                && !Intent.ACTION_SEND_MULTIPLE.equals(action)) {
            return;
        }

        List<Uri> uris = collectIncomingUris(intent);
        if (uris.isEmpty()) {
            return;
        }

        intent.putExtra(EXTRA_IMPORT_HANDLED, true);

        final Context appContext = getApplicationContext();
        final ContentResolver resolver = getContentResolver();
        final String intentMimeType = intent.getType() != null ? intent.getType() : "";

        IMPORT_EXECUTOR.execute(() -> {
            for (Uri uri : uris) {
                copyIncomingUriToSandbox(appContext, resolver, uri, intentMimeType);
            }
        });
    }

    @SuppressWarnings({"deprecation", "unchecked"})
    private static List<Uri> collectIncomingUris(Intent intent) {
        Set<Uri> collected = new LinkedHashSet<>();
        String action = intent.getAction();

        if (Intent.ACTION_VIEW.equals(action)) {
            addIfSupportedScheme(collected, intent.getData());
        } else if (Intent.ACTION_SEND.equals(action)) {
            Object extraStream = intent.getParcelableExtra(Intent.EXTRA_STREAM);
            if (extraStream instanceof Uri) {
                addIfSupportedScheme(collected, (Uri) extraStream);
            }
        } else if (Intent.ACTION_SEND_MULTIPLE.equals(action)) {
            ArrayList<?> streams = intent.getParcelableArrayListExtra(Intent.EXTRA_STREAM);
            if (streams != null) {
                for (Object item : streams) {
                    if (item instanceof Uri) {
                        addIfSupportedScheme(collected, (Uri) item);
                    }
                }
            }
        }

        ClipData clipData = intent.getClipData();
        if (clipData != null) {
            for (int i = 0; i < clipData.getItemCount(); i++) {
                ClipData.Item item = clipData.getItemAt(i);
                if (item != null) {
                    addIfSupportedScheme(collected, item.getUri());
                }
            }
        }

        return new ArrayList<>(collected);
    }

    private static void addIfSupportedScheme(Set<Uri> target, Uri uri) {
        if (uri == null) {
            return;
        }
        String scheme = uri.getScheme();
        if ("content".equalsIgnoreCase(scheme) || "file".equalsIgnoreCase(scheme)) {
            target.add(uri);
        }
    }

    private static File resolvePersistentDataDir(Context context) {
        File externalDir = context.getExternalFilesDir(null);
        if (externalDir != null && (externalDir.exists() || externalDir.mkdirs())) {
            return externalDir;
        }
        return context.getFilesDir();
    }

    private static String resolveWantType(ContentResolver resolver, Uri uri, String fallbackIntentType) {
        try {
            String resolved = resolver.getType(uri);
            if (resolved != null && !resolved.isEmpty() && !"*/*".equals(resolved)) {
                return resolved;
            }
        } catch (Exception ignored) {
        }

        if (fallbackIntentType != null && !"*/*".equals(fallbackIntentType)) {
            return fallbackIntentType;
        }
        return "";
    }

    private static String extractOriginalFileName(ContentResolver resolver, Uri uri) {
        if ("content".equalsIgnoreCase(uri.getScheme())) {
            try (Cursor cursor = resolver.query(
                    uri,
                    new String[]{OpenableColumns.DISPLAY_NAME},
                    null,
                    null,
                    null)) {
                if (cursor != null && cursor.moveToFirst()) {
                    int nameIndex = cursor.getColumnIndex(OpenableColumns.DISPLAY_NAME);
                    if (nameIndex >= 0 && !cursor.isNull(nameIndex)) {
                        String displayName = stripDirectoryPrefix(cursor.getString(nameIndex));
                        if (!displayName.isEmpty()) {
                            return sanitizeFileName(displayName);
                        }
                    }
                }
            } catch (Exception e) {
                Log.w(TAG, "Failed to query DISPLAY_NAME for uri: " + uri, e);
            }
        }

        String segment = uri.getLastPathSegment();
        if (segment != null && !segment.isEmpty()) {
            String stripped = stripDirectoryPrefix(segment);
            if (!stripped.isEmpty()) {
                return sanitizeFileName(stripped);
            }
        }

        String path = uri.getPath();
        if (path != null && !path.isEmpty()) {
            String stripped = stripDirectoryPrefix(path);
            if (!stripped.isEmpty()) {
                return sanitizeFileName(stripped);
            }
        }

        return "imported_" + System.currentTimeMillis();
    }

    private static String stripDirectoryPrefix(String rawPath) {
        if (rawPath == null) {
            return "";
        }
        String normalized = rawPath.trim();
        int slashIdx = Math.max(normalized.lastIndexOf('/'), normalized.lastIndexOf('\\'));
        if (slashIdx >= 0) {
            normalized = normalized.substring(slashIdx + 1);
        }
        return normalized.trim();
    }

    private static String sanitizeFileName(String name) {
        String sanitized = name.replaceAll("[\\\\/:*?\"<>|]", "_").trim();
        return sanitized.isEmpty() ? ("imported_" + System.currentTimeMillis()) : sanitized;
    }

    private static synchronized File allocateDestFile(File importDir, String originalFileName) {
        File candidate = new File(importDir, originalFileName);
        if (!candidate.exists()) {
            return candidate;
        }

        int dotIndex = originalFileName.lastIndexOf('.');
        String baseName = dotIndex > 0 ? originalFileName.substring(0, dotIndex) : originalFileName;
        String ext = dotIndex > 0 ? originalFileName.substring(dotIndex) : "";
        long seq = IMPORT_SEQ.incrementAndGet();
        return new File(importDir, baseName + "_" + System.currentTimeMillis() + "_" + seq + ext);
    }

    private static InputStream openUriStream(ContentResolver resolver, Uri uri) throws Exception {
        if ("file".equalsIgnoreCase(uri.getScheme()) && uri.getPath() != null) {
            return new FileInputStream(new File(uri.getPath()));
        }
        return resolver.openInputStream(uri);
    }

    private static void copyIncomingUriToSandbox(
            Context context,
            ContentResolver resolver,
            Uri uri,
            String fallbackIntentType) {
        File persistentDir = resolvePersistentDataDir(context);
        File importDir = new File(persistentDir, "Imports");
        if (!importDir.exists() && !importDir.mkdirs()) {
            Log.e(TAG, "Failed to create Imports directory: " + importDir.getAbsolutePath());
            return;
        }

        String originalFileName = extractOriginalFileName(resolver, uri);
        String wantType = resolveWantType(resolver, uri, fallbackIntentType);
        File destFile = allocateDestFile(importDir, originalFileName);

        boolean copied = false;
        try (InputStream in = openUriStream(resolver, uri)) {
            if (in == null) {
                Log.e(TAG, "ContentResolver returned null InputStream for uri: " + uri);
                return;
            }
            try (FileOutputStream out = new FileOutputStream(destFile, false)) {
                byte[] buffer = new byte[COPY_BUFFER_SIZE];
                int read;
                while ((read = in.read(buffer)) != -1) {
                    if (read > 0) {
                        out.write(buffer, 0, read);
                    }
                }
                out.flush();
                out.getFD().sync();
                copied = true;
            }
        } catch (Exception e) {
            Log.e(TAG, "Failed to copy incoming uri: " + uri, e);
        } finally {
            if (!copied && destFile.exists()) {
                //noinspection ResultOfMethodCallIgnored
                destFile.delete();
            }
        }

        if (copied) {
            enqueueAndNotifyUnity(persistentDir, destFile, originalFileName, uri.toString(), wantType);
        }
    }

    private static void enqueueAndNotifyUnity(
            File persistentDir,
            File destFile,
            String originalFileName,
            String sourceUri,
            String wantType) {
        File pendingDir = new File(persistentDir, "PendingImports");
        if (!pendingDir.exists() && !pendingDir.mkdirs()) {
            Log.e(TAG, "Failed to create PendingImports directory: " + pendingDir.getAbsolutePath());
            return;
        }

        long seq = IMPORT_SEQ.incrementAndGet();
        String token = System.currentTimeMillis() + "_" + seq;
        File tempFile = new File(pendingDir, token + ".tmp");
        File finalFile = new File(pendingDir, token + ".json");

        try {
            JSONObject record = new JSONObject();
            record.put("sandboxFilePath", destFile.getAbsolutePath());
            record.put("originalFileName", originalFileName);
            record.put("sourceUri", sourceUri);
            record.put("wantType", wantType != null ? wantType : "");
            String payload = record.toString();

            try (FileOutputStream out = new FileOutputStream(tempFile, false)) {
                out.write(payload.getBytes(StandardCharsets.UTF_8));
                out.flush();
                out.getFD().sync();
            }

            if (!tempFile.renameTo(finalFile)) {
                Log.e(TAG, "Failed to atomically rename temp queue file to: " + finalFile.getAbsolutePath());
                //noinspection ResultOfMethodCallIgnored
                tempFile.delete();
                return;
            }

            try {
                UnityPlayer.UnitySendMessage(UNITY_RECEIVER_OBJECT, UNITY_RECEIVER_METHOD, payload);
            } catch (Throwable ignored) {
                // Cold start before Unity C# runtime is ready; PendingImports/*.json will be consumed on startup.
            }
        } catch (Exception e) {
            Log.e(TAG, "Failed to write PendingImportRecord json", e);
            if (tempFile.exists()) {
                //noinspection ResultOfMethodCallIgnored
                tempFile.delete();
            }
        }
    }

    public static void shareFile(final Activity activity, final String filePath, final String chooserTitle) {
        if (activity == null || filePath == null || filePath.isEmpty()) {
            return;
        }

        activity.runOnUiThread(() -> {
            try {
                File source = new File(filePath);
                if (!source.isFile()) {
                    Log.e(TAG, "Share source file does not exist: " + filePath);
                    return;
                }

                File exportDir = new File(activity.getCacheDir(), PurimaiLogShareProvider.EXPORT_DIR_NAME);
                if (!exportDir.exists() && !exportDir.mkdirs()) {
                    Log.e(TAG, "Failed to create share cache directory: " + exportDir.getAbsolutePath());
                    return;
                }

                File sharedFile = new File(exportDir, source.getName());
                if (!source.getCanonicalPath().equals(sharedFile.getCanonicalPath())) {
                    File[] oldFiles = exportDir.listFiles();
                    if (oldFiles != null) {
                        for (File oldFile : oldFiles) {
                            //noinspection ResultOfMethodCallIgnored
                            oldFile.delete();
                        }
                    }

                    try (InputStream in = new FileInputStream(source);
                         FileOutputStream out = new FileOutputStream(sharedFile, false)) {
                        byte[] buffer = new byte[64 * 1024];
                        int read;
                        while ((read = in.read(buffer)) > 0) {
                            out.write(buffer, 0, read);
                        }
                        out.flush();
                    }
                }

                Uri contentUri = PurimaiLogShareProvider.buildUri(activity, sharedFile.getName());
                Intent sendIntent = new Intent(Intent.ACTION_SEND);
                sendIntent.setType(PurimaiLogShareProvider.ZIP_MIME_TYPE);
                sendIntent.putExtra(Intent.EXTRA_STREAM, contentUri);
                sendIntent.setClipData(ClipData.newRawUri(sharedFile.getName(), contentUri));
                sendIntent.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);

                Intent chooser = Intent.createChooser(sendIntent, chooserTitle != null ? chooserTitle : sharedFile.getName());
                chooser.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
                activity.startActivity(chooser);
            } catch (Exception e) {
                Log.e(TAG, "Failed to launch Android share sheet for: " + filePath, e);
            }
        });
    }
}
