package flickcity.recorder;

import android.app.Activity;
import android.content.Intent;
import android.media.projection.MediaProjectionManager;
import android.os.Build;
import android.os.Bundle;

/**
 * An invisible activity that asks Android for permission to capture the screen (the system's "Start recording?"
 * dialog), and on a yes starts RecorderService with the answer. It finishes straight away either way.
 */
public class ProjectionActivity extends Activity {
    static final int REQUEST = 4711;
    boolean asked;

    @Override
    protected void onCreate(Bundle saved) {
        super.onCreate(saved);
        if (saved != null) asked = saved.getBoolean("asked");
        if (asked) return;
        asked = true;
        try {
            MediaProjectionManager mpm = (MediaProjectionManager) getSystemService(MEDIA_PROJECTION_SERVICE);
            startActivityForResult(mpm.createScreenCaptureIntent(), REQUEST);
        } catch (Exception e) {
            ScreenRecorder.finish("error:" + e.getMessage());
            close();
        }
    }

    @Override
    protected void onSaveInstanceState(Bundle out) {
        super.onSaveInstanceState(out);
        out.putBoolean("asked", asked);
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        if (requestCode != REQUEST) return;
        if (resultCode != RESULT_OK || data == null) {
            ScreenRecorder.finish("denied");
        } else {
            try {
                Intent svc = new Intent(this, RecorderService.class);
                svc.putExtra(RecorderService.EXTRA_CODE, resultCode);
                svc.putExtra(RecorderService.EXTRA_DATA, data);
                if (Build.VERSION.SDK_INT >= 26) startForegroundService(svc);
                else startService(svc);
            } catch (Exception e) {
                ScreenRecorder.finish("error:" + e.getMessage());
            }
        }
        close();
    }

    void close() {
        finish();
        overridePendingTransition(0, 0);
    }
}
