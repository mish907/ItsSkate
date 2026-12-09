package flickcity.recorder;

import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.Service;
import android.content.Intent;
import android.content.pm.ServiceInfo;
import android.media.projection.MediaProjection;
import android.media.projection.MediaProjectionManager;
import android.os.Build;
import android.os.IBinder;

/**
 * The foreground service Android requires while the screen is captured (with its "Recording" notification). It turns
 * the permission ProjectionActivity got into a MediaProjection and runs a RecorderSession until it's stopped.
 */
public class RecorderService extends Service {
    static final String EXTRA_CODE = "code", EXTRA_DATA = "data";
    static final String CHANNEL = "flickcity_recording";
    static final int NOTIFICATION = 4712;

    RecorderSession session;

    @Override
    public IBinder onBind(Intent intent) { return null; }

    @Override
    public int onStartCommand(Intent intent, int flags, int startId) {
        if (intent == null || session != null) return START_NOT_STICKY;
        try {
            // a foreground service of the media projection type has to be running before the projection is made
            Notification n = buildNotification();
            if (Build.VERSION.SDK_INT >= 29) startForeground(NOTIFICATION, n, ServiceInfo.FOREGROUND_SERVICE_TYPE_MEDIA_PROJECTION);
            else startForeground(NOTIFICATION, n);

            int code = intent.getIntExtra(EXTRA_CODE, 0);
            Intent data = Build.VERSION.SDK_INT >= 33
                ? intent.getParcelableExtra(EXTRA_DATA, Intent.class)
                : intent.getParcelableExtra(EXTRA_DATA);
            MediaProjectionManager mpm = (MediaProjectionManager) getSystemService(MEDIA_PROJECTION_SERVICE);
            MediaProjection projection = mpm.getMediaProjection(code, data);
            if (projection == null) throw new IllegalStateException("no projection");
            session = new RecorderSession(this, projection, ScreenRecorder.sampleRate, ScreenRecorder.channels);
            ScreenRecorder.session = session;
            session.start();
            ScreenRecorder.state = ScreenRecorder.RECORDING;
        } catch (Exception e) {
            ScreenRecorder.finish("error:" + e.getMessage());
            session = null;
            shutDown();
        }
        return START_NOT_STICKY;
    }

    /** The session has finished (saved or failed): the service goes. */
    void sessionDone() {
        session = null;
        shutDown();
    }

    void shutDown() {
        try {
            if (Build.VERSION.SDK_INT >= 24) stopForeground(STOP_FOREGROUND_REMOVE);
            else stopForeground(true);
        } catch (Exception ignored) { }
        stopSelf();
    }

    @Override
    public void onDestroy() {
        RecorderSession s = session;
        if (s != null) s.requestStop();
        super.onDestroy();
    }

    Notification buildNotification() {
        String title = "Flick City is recording";
        if (Build.VERSION.SDK_INT >= 26) {
            NotificationManager nm = (NotificationManager) getSystemService(NOTIFICATION_SERVICE);
            if (nm.getNotificationChannel(CHANNEL) == null)
                nm.createNotificationChannel(new NotificationChannel(CHANNEL, "Video recording", NotificationManager.IMPORTANCE_LOW));
            return new Notification.Builder(this, CHANNEL)
                .setContentTitle(title)
                .setSmallIcon(getApplicationInfo().icon)
                .setOngoing(true)
                .build();
        }
        return new Notification.Builder(this)
            .setContentTitle(title)
            .setSmallIcon(getApplicationInfo().icon)
            .setOngoing(true)
            .build();
    }
}
