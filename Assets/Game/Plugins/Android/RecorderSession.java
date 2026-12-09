package flickcity.recorder;

import android.content.ContentResolver;
import android.content.ContentValues;
import android.content.Context;
import android.hardware.display.DisplayManager;
import android.hardware.display.VirtualDisplay;
import android.media.MediaCodec;
import android.media.MediaCodecInfo;
import android.media.MediaFormat;
import android.media.MediaMuxer;
import android.media.MediaScannerConnection;
import android.media.projection.MediaProjection;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.Environment;
import android.os.Handler;
import android.os.Looper;
import android.provider.MediaStore;
import android.util.DisplayMetrics;
import android.view.Display;
import android.view.Surface;

import java.io.File;
import java.io.FileInputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.nio.ByteBuffer;
import java.text.SimpleDateFormat;
import java.util.Date;
import java.util.Locale;

/**
 * One recording. The screen goes through a VirtualDisplay into an H.264 encoder's input surface; the game's sound
 * comes in as PCM (writeAudio) to an AAC encoder; a thread drains both into an MP4 muxer. The muxer can only start
 * once it knows both tracks, so whatever comes out before that is dropped, and the video then starts at a fresh key
 * frame. If no sound arrives at all, the video is saved on its own. Stopping ends both streams, waits for the
 * encoders to finish, closes the file and copies it into the gallery (Movies/Flick City).
 */
final class RecorderSession {
    static final String FOLDER = "Flick City";
    static final int MAX_LONG = 1920, MAX_SHORT = 1080;

    final RecorderService service;
    final MediaProjection projection;
    final int sampleRate, channels;
    final Object audioLock = new Object();
    final Handler main = new Handler(Looper.getMainLooper());

    MediaCodec video, audio;
    Surface input;
    VirtualDisplay display;
    MediaMuxer muxer;
    File file;
    Thread drain;
    int videoTrack = -1, audioTrack = -1;
    boolean muxing, videoKeyed, videoDone, audioDone, audioEnded, noAudio;
    volatile boolean stopping;
    long framesIn;          // audio frames (samples per channel) queued so far
    long audioBaseUs = -1;  // the clock time of the first sound
    long startNs, videoFormatAt = -1;
    int videoSamples;

    RecorderSession(RecorderService service, MediaProjection projection, int sampleRate, int channels) {
        this.service = service;
        this.projection = projection;
        this.sampleRate = sampleRate;
        this.channels = channels;
    }

    float seconds() { return startNs == 0 ? 0f : (System.nanoTime() - startNs) / 1e9f; }

    void start() throws Exception {
        DisplayMetrics dm = new DisplayMetrics();
        DisplayManager dmg = (DisplayManager) service.getSystemService(Context.DISPLAY_SERVICE);
        Display d = dmg.getDisplay(Display.DEFAULT_DISPLAY);
        d.getRealMetrics(dm);
        int sw = dm.widthPixels, sh = dm.heightPixels;

        // the screen's shape, at most 1920 x 1080 (what every phone's encoder takes), in multiples of 16
        float s = Math.min(1f, Math.min(MAX_LONG / (float) Math.max(sw, sh), MAX_SHORT / (float) Math.min(sw, sh)));
        int w = Math.max(16, Math.round(sw * s / 16f) * 16), h = Math.max(16, Math.round(sh * s / 16f) * 16);
        try {
            video = makeVideo(w, h);
        } catch (Exception e) {
            // some encoders are pickier: try 720p's size
            s = Math.min(1280f / Math.max(sw, sh), 720f / Math.min(sw, sh));
            w = Math.round(sw * s / 16f) * 16;
            h = Math.round(sh * s / 16f) * 16;
            video = makeVideo(w, h);
        }
        input = video.createInputSurface();
        video.start();

        try {
            MediaFormat af = MediaFormat.createAudioFormat(MediaFormat.MIMETYPE_AUDIO_AAC, sampleRate, channels);
            af.setInteger(MediaFormat.KEY_AAC_PROFILE, MediaCodecInfo.CodecProfileLevel.AACObjectLC);
            af.setInteger(MediaFormat.KEY_BIT_RATE, 160000);
            af.setInteger(MediaFormat.KEY_MAX_INPUT_SIZE, 32768);
            audio = MediaCodec.createEncoderByType(MediaFormat.MIMETYPE_AUDIO_AAC);
            audio.configure(af, null, null, MediaCodec.CONFIGURE_FLAG_ENCODE);
            audio.start();
        } catch (Exception e) {
            if (audio != null) try { audio.release(); } catch (Exception ignored) { }
            audio = null;
            noAudio = true;
            audioDone = true;
        }

        file = new File(service.getCacheDir(), "recording.mp4");
        if (file.exists()) file.delete();
        muxer = new MediaMuxer(file.getAbsolutePath(), MediaMuxer.OutputFormat.MUXER_OUTPUT_MPEG_4);

        // Android 14 wants the callback registered before the virtual display is made. It stops when the user ends
        // the capture from the system (the notification, the status bar chip).
        projection.registerCallback(new MediaProjection.Callback() {
            @Override public void onStop() { requestStop(); }
        }, main);
        display = projection.createVirtualDisplay("FlickCityRecording", w, h, dm.densityDpi,
            DisplayManager.VIRTUAL_DISPLAY_FLAG_AUTO_MIRROR, input, null, null);

        startNs = System.nanoTime();
        drain = new Thread(this::drainLoop, "FlickCityRecorder");
        drain.start();
    }

    MediaCodec makeVideo(int w, int h) throws Exception {
        MediaFormat vf = MediaFormat.createVideoFormat(MediaFormat.MIMETYPE_VIDEO_AVC, w, h);
        vf.setInteger(MediaFormat.KEY_COLOR_FORMAT, MediaCodecInfo.CodecCapabilities.COLOR_FormatSurface);
        vf.setInteger(MediaFormat.KEY_BIT_RATE, Math.max(4000000, Math.min(12000000, (int) (w * (long) h * 5))));
        vf.setInteger(MediaFormat.KEY_FRAME_RATE, 60);
        vf.setInteger(MediaFormat.KEY_I_FRAME_INTERVAL, 1);
        // a still screen (a pause) still gets frames, so the video keeps time with the sound
        vf.setLong(MediaFormat.KEY_REPEAT_PREVIOUS_FRAME_AFTER, 100000);
        MediaCodec c = MediaCodec.createEncoderByType(MediaFormat.MIMETYPE_VIDEO_AVC);
        try {
            c.configure(vf, null, null, MediaCodec.CONFIGURE_FLAG_ENCODE);
        } catch (Exception e) {
            c.release();
            throw e;
        }
        return c;
    }

    // ------------------------------------------------------------------ sound in

    void writeAudio(byte[] pcm, int length) {
        synchronized (audioLock) {
            if (audio == null || audioEnded || stopping) return;
            int frameBytes = 2 * channels;
            long chunkUs = (length / frameBytes) * 1000000L / sampleRate;
            long nowUs = System.nanoTime() / 1000;
            if (audioBaseUs < 0) audioBaseUs = nowUs - chunkUs;
            // the sound stalled a while (the game was held up): skip its clock ahead so it stays with the picture
            long behind = (nowUs - chunkUs) - (audioBaseUs + framesIn * 1000000L / sampleRate);
            if (behind > 200000) framesIn += behind * sampleRate / 1000000L;
            int off = 0;
            try {
                while (off < length) {
                    int index = audio.dequeueInputBuffer(5000);
                    if (index < 0) {
                        // the encoder is behind: this bit of sound is dropped, its time left silent
                        framesIn += (length - off) / frameBytes;
                        return;
                    }
                    ByteBuffer buf = audio.getInputBuffer(index);
                    buf.clear();
                    int n = Math.min(length - off, buf.remaining());
                    n -= n % frameBytes;
                    buf.put(pcm, off, n);
                    long pts = audioBaseUs + framesIn * 1000000L / sampleRate;
                    audio.queueInputBuffer(index, 0, n, pts, 0);
                    framesIn += n / frameBytes;
                    off += n;
                }
            } catch (Exception ignored) { }
        }
    }

    void endAudio() {
        synchronized (audioLock) {
            if (audio == null || audioEnded) return;
            audioEnded = true;
            try {
                int index = audio.dequeueInputBuffer(100000);
                if (index >= 0) {
                    long pts = Math.max(0, audioBaseUs) + framesIn * 1000000L / sampleRate;
                    audio.queueInputBuffer(index, 0, 0, pts, MediaCodec.BUFFER_FLAG_END_OF_STREAM);
                } else audioDone = true;
            } catch (Exception e) {
                audioDone = true;
            }
        }
    }

    // ------------------------------------------------------------------ out to the file

    void requestStop() {
        if (stopping) return;
        stopping = true;
        ScreenRecorder.state = ScreenRecorder.SAVING;
        endAudio();
        try { video.signalEndOfInputStream(); } catch (Exception e) { videoDone = true; }
    }

    void drainLoop() {
        MediaCodec.BufferInfo info = new MediaCodec.BufferInfo();
        long stopAt = 0;
        String result;
        try {
            while (!(videoDone && audioDone)) {
                if (!videoDone) drainVideo(info);
                if (!audioDone) drainAudio(info);
                // no sound by the time the video is under way: go on without it
                if (!muxing && videoTrack >= 0 && audioTrack < 0 && videoFormatAt > 0 && System.nanoTime() - videoFormatAt > 1500000000L) {
                    noAudio = true;
                    startMuxer();
                }
                if (stopping) {
                    if (stopAt == 0) stopAt = System.nanoTime();
                    else if (System.nanoTime() - stopAt > 3000000000L) break;   // an encoder never finished: save what's there
                }
            }
            result = finishFile();
        } catch (Exception e) {
            result = "error:" + e.getMessage();
        }
        release();
        if (file != null && file.exists() && !result.startsWith("saved")) file.delete();
        ScreenRecorder.finish(result);
        main.post(service::sessionDone);
    }

    void drainVideo(MediaCodec.BufferInfo info) {
        int index = video.dequeueOutputBuffer(info, 10000);
        if (index == MediaCodec.INFO_OUTPUT_FORMAT_CHANGED) {
            if (videoTrack < 0) {
                videoTrack = muxer.addTrack(video.getOutputFormat());
                videoFormatAt = System.nanoTime();
                tryStartMuxer();
            }
            return;
        }
        if (index < 0) return;
        ByteBuffer buf = video.getOutputBuffer(index);
        boolean config = (info.flags & MediaCodec.BUFFER_FLAG_CODEC_CONFIG) != 0;
        boolean key = (info.flags & MediaCodec.BUFFER_FLAG_KEY_FRAME) != 0;
        if (muxing && !config && info.size > 0 && buf != null && (videoKeyed || key)) {
            videoKeyed = true;
            buf.position(info.offset);
            buf.limit(info.offset + info.size);
            muxer.writeSampleData(videoTrack, buf, info);
            videoSamples++;
        }
        video.releaseOutputBuffer(index, false);
        if ((info.flags & MediaCodec.BUFFER_FLAG_END_OF_STREAM) != 0) videoDone = true;
    }

    void drainAudio(MediaCodec.BufferInfo info) {
        if (audio == null) { audioDone = true; return; }
        int index = audio.dequeueOutputBuffer(info, 0);
        if (index == MediaCodec.INFO_OUTPUT_FORMAT_CHANGED) {
            if (audioTrack < 0 && !muxing) {
                audioTrack = muxer.addTrack(audio.getOutputFormat());
                tryStartMuxer();
            }
            return;
        }
        if (index < 0) return;
        ByteBuffer buf = audio.getOutputBuffer(index);
        boolean config = (info.flags & MediaCodec.BUFFER_FLAG_CODEC_CONFIG) != 0;
        if (muxing && audioTrack >= 0 && videoKeyed && !config && info.size > 0 && buf != null) {
            buf.position(info.offset);
            buf.limit(info.offset + info.size);
            muxer.writeSampleData(audioTrack, buf, info);
        }
        audio.releaseOutputBuffer(index, false);
        if ((info.flags & MediaCodec.BUFFER_FLAG_END_OF_STREAM) != 0) audioDone = true;
    }

    void tryStartMuxer() {
        if (!muxing && videoTrack >= 0 && (audioTrack >= 0 || noAudio)) startMuxer();
    }

    void startMuxer() {
        if (muxing) return;
        muxer.start();
        muxing = true;
        // what the encoder sent before this is gone, so begin with a key frame
        try {
            Bundle b = new Bundle();
            b.putInt(MediaCodec.PARAMETER_KEY_REQUEST_SYNC_FRAME, 0);
            video.setParameters(b);
        } catch (Exception ignored) { }
    }

    String finishFile() throws Exception {
        if (!muxing || videoSamples == 0) return "short";
        muxer.stop();
        muxer.release();
        muxer = null;
        return "saved:" + publish();
    }

    // Copies the finished file into the gallery: Movies/Flick City. Android 10 and later through MediaStore (no
    // permission needed); before that into the app's own Movies folder, which the media scanner then finds.
    String publish() throws Exception {
        String name = "FlickCity_" + new SimpleDateFormat("yyyyMMdd_HHmmss", Locale.US).format(new Date()) + ".mp4";
        if (Build.VERSION.SDK_INT >= 29) {
            ContentResolver cr = service.getContentResolver();
            ContentValues v = new ContentValues();
            v.put(MediaStore.Video.Media.DISPLAY_NAME, name);
            v.put(MediaStore.Video.Media.MIME_TYPE, "video/mp4");
            v.put(MediaStore.Video.Media.RELATIVE_PATH, Environment.DIRECTORY_MOVIES + "/" + FOLDER);
            v.put(MediaStore.Video.Media.IS_PENDING, 1);
            Uri uri = cr.insert(MediaStore.Video.Media.getContentUri(MediaStore.VOLUME_EXTERNAL_PRIMARY), v);
            if (uri == null) throw new IllegalStateException("gallery refused the video");
            try (InputStream in = new FileInputStream(file); OutputStream out = cr.openOutputStream(uri)) {
                if (out == null) throw new IllegalStateException("gallery refused the video");
                byte[] b = new byte[1 << 16];
                int n;
                while ((n = in.read(b)) > 0) out.write(b, 0, n);
            } catch (Exception e) {
                cr.delete(uri, null, null);
                throw e;
            }
            v.clear();
            v.put(MediaStore.Video.Media.IS_PENDING, 0);
            cr.update(uri, v, null, null);
            file.delete();
            return Environment.DIRECTORY_MOVIES + "/" + FOLDER + "/" + name;
        }
        File dir = new File(service.getExternalFilesDir(Environment.DIRECTORY_MOVIES), FOLDER);
        if (!dir.exists() && !dir.mkdirs()) throw new IllegalStateException("no folder for the video");
        File dest = new File(dir, name);
        if (!file.renameTo(dest)) {
            try (InputStream in = new FileInputStream(file); OutputStream out = new java.io.FileOutputStream(dest)) {
                byte[] b = new byte[1 << 16];
                int n;
                while ((n = in.read(b)) > 0) out.write(b, 0, n);
            }
            file.delete();
        }
        MediaScannerConnection.scanFile(service, new String[] { dest.getAbsolutePath() }, new String[] { "video/mp4" }, null);
        return dest.getAbsolutePath();
    }

    void release() {
        try { if (display != null) display.release(); } catch (Exception ignored) { }
        try { projection.stop(); } catch (Exception ignored) { }
        try { video.stop(); } catch (Exception ignored) { }
        try { video.release(); } catch (Exception ignored) { }
        synchronized (audioLock) {
            audioEnded = true;
            if (audio != null) {
                try { audio.stop(); } catch (Exception ignored) { }
                try { audio.release(); } catch (Exception ignored) { }
                audio = null;
            }
        }
        try { if (input != null) input.release(); } catch (Exception ignored) { }
        if (muxer != null) {
            try { if (muxing) muxer.stop(); } catch (Exception ignored) { }
            try { muxer.release(); } catch (Exception ignored) { }
            muxer = null;
        }
    }
}
