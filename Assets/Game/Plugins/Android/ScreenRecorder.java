package flickcity.recorder;

import android.app.Activity;
import android.content.Intent;

/**
 * Records the game to a video on the phone (VideoRecorder.cs drives it). Starting asks Android for permission to
 * capture the screen (ProjectionActivity), then a foreground service (RecorderService) records the screen with
 * MediaProjection into an H.264 encoder while the game feeds its own sound in (writeAudio, from Unity's audio
 * listener) to an AAC encoder; both go into an MP4 (RecorderSession). Stopping finishes the file and puts it in
 * the phone's gallery, under Movies/Flick City.
 * Everything Unity needs is static here, called through JNI: start, stop, writeAudio, and the state and the last
 * result to poll.
 */
public final class ScreenRecorder {
    public static final int IDLE = 0, ASKING = 1, RECORDING = 2, SAVING = 3;

    static volatile int state = IDLE;
    static volatile String message = "";
    static volatile int messageSerial = 0;
    static volatile RecorderSession session;
    static int sampleRate = 48000, channels = 2;

    private ScreenRecorder() {}

    /** Asks to capture the screen, then records. sampleRate and channels are the game's sound (16-bit PCM from writeAudio). */
    public static synchronized boolean start(Activity activity, int rate, int chans) {
        if (state != IDLE || activity == null) return false;
        sampleRate = rate > 0 ? rate : 48000;
        channels = chans == 1 ? 1 : 2;
        state = ASKING;
        try {
            Intent i = new Intent(activity, ProjectionActivity.class);
            activity.startActivity(i);
        } catch (Exception e) {
            finish("error:" + e.getMessage());
            return false;
        }
        try {
            activity.overridePendingTransition(0, 0);
        } catch (Exception ignored) { }
        return true;
    }

    /** Stops and saves (the saving goes on in the background; poll getState / getMessage). */
    public static void stop() {
        RecorderSession s = session;
        if (s != null) s.requestStop();
    }

    /** The game's sound, 16-bit little-endian PCM, interleaved. */
    public static void writeAudio(byte[] pcm, int length) {
        RecorderSession s = session;
        if (s != null && state == RECORDING) s.writeAudio(pcm, length);
    }

    public static int getState() { return state; }
    public static String getMessage() { return message; }
    /** Goes up by one with every new message, so the game can tell a new one from the last. */
    public static int getMessageSerial() { return messageSerial; }

    /** Seconds recorded so far. */
    public static float getSeconds() {
        RecorderSession s = session;
        return s != null ? s.seconds() : 0f;
    }

    static synchronized void finish(String msg) {
        session = null;
        state = IDLE;
        message = msg;
        messageSerial++;
    }
}
