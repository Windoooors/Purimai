package org.setchin.purimai.fileimport;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.content.Context;
import android.database.Cursor;
import android.database.MatrixCursor;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import android.provider.OpenableColumns;

import java.io.File;
import java.io.FileNotFoundException;
import java.io.IOException;

public class PurimaiLogShareProvider extends ContentProvider {
    static final String EXPORT_DIR_NAME = "LogExports";
    static final String ZIP_MIME_TYPE = "application/zip";

    private static final String[] DEFAULT_COLUMNS = {
            OpenableColumns.DISPLAY_NAME,
            OpenableColumns.SIZE
    };

    static String getAuthority(Context context) {
        return context.getPackageName() + ".logshare";
    }

    static Uri buildUri(Context context, String fileName) {
        return new Uri.Builder()
                .scheme("content")
                .authority(getAuthority(context))
                .appendPath(fileName)
                .build();
    }

    @Override
    public boolean onCreate() {
        return true;
    }

    @Override
    public String getType(Uri uri) {
        return ZIP_MIME_TYPE;
    }

    @Override
    public Cursor query(Uri uri, String[] projection, String selection, String[] selectionArgs, String sortOrder) {
        File file;
        try {
            file = resolveFile(uri);
        } catch (FileNotFoundException e) {
            return new MatrixCursor(projection != null ? projection : DEFAULT_COLUMNS, 0);
        }

        String[] cols = projection != null ? projection : DEFAULT_COLUMNS;
        MatrixCursor cursor = new MatrixCursor(cols, 1);
        Object[] row = new Object[cols.length];
        for (int i = 0; i < cols.length; i++) {
            if (OpenableColumns.DISPLAY_NAME.equals(cols[i])) {
                row[i] = file.getName();
            } else if (OpenableColumns.SIZE.equals(cols[i])) {
                row[i] = file.length();
            }
        }
        cursor.addRow(row);
        return cursor;
    }

    @Override
    public ParcelFileDescriptor openFile(Uri uri, String mode) throws FileNotFoundException {
        if (!"r".equals(mode)) {
            throw new SecurityException("Only read-only access is permitted.");
        }
        File file = resolveFile(uri);
        return ParcelFileDescriptor.open(file, ParcelFileDescriptor.MODE_READ_ONLY);
    }

    @Override
    public Uri insert(Uri uri, ContentValues values) {
        throw new UnsupportedOperationException("Read-only provider.");
    }

    @Override
    public int delete(Uri uri, String selection, String[] selectionArgs) {
        throw new UnsupportedOperationException("Read-only provider.");
    }

    @Override
    public int update(Uri uri, ContentValues values, String selection, String[] selectionArgs) {
        throw new UnsupportedOperationException("Read-only provider.");
    }

    private File resolveFile(Uri uri) throws FileNotFoundException {
        Context context = getContext();
        if (context == null || uri == null) {
            throw new FileNotFoundException("Invalid URI or context.");
        }

        String fileName = uri.getLastPathSegment();
        if (fileName == null || fileName.isEmpty() || !fileName.endsWith(".zip")) {
            throw new FileNotFoundException("Unsupported shared file.");
        }

        File root = new File(context.getCacheDir(), EXPORT_DIR_NAME);
        File target = new File(root, fileName);

        try {
            String rootCanonical = root.getCanonicalPath() + File.separator;
            String targetCanonical = target.getCanonicalPath();
            if (!targetCanonical.startsWith(rootCanonical) || !target.isFile()) {
                throw new FileNotFoundException("File not found: " + fileName);
            }
            return target;
        } catch (IOException e) {
            throw new FileNotFoundException("Failed to resolve file: " + fileName);
        }
    }
}
