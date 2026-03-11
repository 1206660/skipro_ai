using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using FFmpeg.AutoGen;

namespace SkiproAI.App;

public partial class MainWindowViewModel : ObservableObject
{
    [ObservableProperty]
    private string _title = "Skipro AI - MVP";
    
    [ObservableProperty]
    private bool _isPlaying = false;
    
    [ObservableProperty]
    private double _progress = 0;
    
    [ObservableProperty]
    private TimeSpan _currentTime = TimeSpan.Zero;
    
    [ObservableProperty]
    private TimeSpan _totalTime = TimeSpan.Zero;
    
    [ObservableProperty]
    private int _currentFrameNumber = 0;
    
    [ObservableProperty]
    private int _totalFrames = 0;
    
    [ObservableProperty]
    private double _speed = 0;
    
    [ObservableProperty]
    private double _angle = 0;
    
    [ObservableProperty]
    private double _gForce = 0;
    
    [ObservableProperty]
    private Bitmap? _currentFrame;
    
    public bool IsSeeking { get; set; } = false;
    
    // FFmpeg相关字段
    private unsafe AVFormatContext* _formatContext = null;
    private unsafe AVCodecContext* _codecContext = null;
    private int _videoStreamIndex = -1;
    private double _fps = 0;
    private CancellationTokenSource? _playCts;
    private Random _random = new Random();

    public unsafe void LoadVideo(string filePath)
    {
        // 清理之前的资源
        CleanupResources();
        
        fixed (AVFormatContext** formatContextPtr = &_formatContext)
        {
            if (ffmpeg.avformat_open_input(formatContextPtr, filePath, null, null) != 0)
            {
                MessageBox.Show("Could not open video file");
                return;
            }
        }

        if (ffmpeg.avformat_find_stream_info(_formatContext, null) < 0)
        {
            MessageBox.Show("Could not find stream information");
            return;
        }

        // 查找视频流
        for (int i = 0; i < _formatContext->nb_streams; i++)
        {
            if (_formatContext->streams[i]->codecpar->codec_type == AVMediaType.AVMEDIA_TYPE_VIDEO)
            {
                _videoStreamIndex = i;
                break;
            }
        }

        if (_videoStreamIndex == -1)
        {
            MessageBox.Show("Could not find video stream");
            return;
        }

        // 获取解码器参数
        var codecParams = _formatContext->streams[_videoStreamIndex]->codecpar;
        var codec = ffmpeg.avcodec_find_decoder(codecParams->codec_id);
        if (codec == null)
        {
            MessageBox.Show("Unsupported codec");
            return;
        }

        // 创建解码器上下文
        _codecContext = ffmpeg.avcodec_alloc_context3(codec);
        if (ffmpeg.avcodec_parameters_to_context(_codecContext, codecParams) < 0)
        {
            MessageBox.Show("Could not copy codec parameters");
            return;
        }

        if (ffmpeg.avcodec_open2(_codecContext, codec, null) < 0)
        {
            MessageBox.Show("Could not open codec");
            return;
        }

        // 获取视频信息
        _totalFrames = (int)_formatContext->streams[_videoStreamIndex]->nb_frames;
        _fps = ffmpeg.av_q2d(_formatContext->streams[_videoStreamIndex]->r_frame_rate);
        _totalTime = TimeSpan.FromSeconds(_totalFrames / _fps);
        
        // 读取第一帧
        ReadFrame(0);
    }

    public void TogglePlayPause()
    {
        if (IsPlaying)
        {
            Pause();
        }
        else
        {
            Play();
        }
    }

    public void Play()
    {
        if (_codecContext == null) return;
        
        IsPlaying = true;
        _playCts = new CancellationTokenSource();
        
        Task.Run(async () =>
        {
            while (!_playCts.Token.IsCancellationRequested && IsPlaying)
            {
                if (!IsSeeking)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        NextFrame();
                    });
                }
                await Task.Delay((int)(1000 / _fps));
            }
        }, _playCts.Token);
    }

    public void Pause()
    {
        IsPlaying = false;
        _playCts?.Cancel();
    }

    public void PreviousFrame()
    {
        if (_currentFrameNumber > 0)
        {
            ReadFrame(_currentFrameNumber - 1);
        }
    }

    public void NextFrame()
    {
        if (_currentFrameNumber < _totalFrames - 1)
        {
            ReadFrame(_currentFrameNumber + 1);
        }
        else
        {
            Pause();
        }
    }

    public void SeekToPosition(double position)
    {
        var frameNumber = (int)(position / 100 * _totalFrames);
        ReadFrame(frameNumber);
    }

    private unsafe void ReadFrame(int frameNumber)
    {
        if (_codecContext == null || _formatContext == null) return;
        
        // 跳转到指定帧
        var stream = _formatContext->streams[_videoStreamIndex];
        var timestamp = (long)(frameNumber * stream->time_base.den / (stream->time_base.num * _fps));
        ffmpeg.av_seek_frame(_formatContext, _videoStreamIndex, timestamp, ffmpeg.AVSEEK_FLAG_BACKWARD);
        
        // 解码帧
        var packet = ffmpeg.av_packet_alloc();
        var frame = ffmpeg.av_frame_alloc();
        
        while (ffmpeg.av_read_frame(_formatContext, packet) >= 0)
        {
            if (packet->stream_index == _videoStreamIndex)
            {
                ffmpeg.avcodec_send_packet(_codecContext, packet);
                if (ffmpeg.avcodec_receive_frame(_codecContext, frame) == 0)
                {
                    // 转换为Bitmap
                    CurrentFrame = ConvertToBitmap(frame, _codecContext->width, _codecContext->height);
                    CurrentFrameNumber = frameNumber;
                    CurrentTime = TimeSpan.FromSeconds(frameNumber / _fps);
                    Progress = (double)frameNumber / _totalFrames * 100;
                    
                    // 生成模拟数据
                    GenerateMockData();
                    
                    break;
                }
            }
            ffmpeg.av_packet_unref(packet);
        }
        
        ffmpeg.av_frame_free(&frame);
        ffmpeg.av_packet_free(&packet);
    }

    private unsafe Bitmap ConvertToBitmap(AVFrame* frame, int width, int height)
    {
        // 简单的RGB转换（实际项目中需要正确的颜色空间转换）
        var bitmap = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
        var bitmapData = bitmap.LockBits(new Rectangle(0, 0, width, height), 
            System.Drawing.Imaging.ImageLockMode.WriteOnly, bitmap.PixelFormat);
        
        // 这里简化处理，实际需要YUV到RGB的转换
        // MVP版本暂时用纯色填充
        using (var g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.DarkGray);
            g.DrawString($"Frame {CurrentFrameNumber}", 
                new Font("Arial", 32), Brushes.White, 
                new PointF(width/2 - 100, height/2 - 20));
        }
        
        bitmap.UnlockBits(bitmapData);
        return bitmap;
    }

    private void GenerateMockData()
    {
        // 生成模拟的运动数据，随帧号变化
        var baseValue = Math.Sin(CurrentFrameNumber * 0.01) * 20;
        Speed = 50 + baseValue + _random.NextDouble() * 10;
        Angle = 10 + Math.Sin(CurrentFrameNumber * 0.02) * 15 + _random.NextDouble() * 5;
        GForce = 1 + Math.Cos(CurrentFrameNumber * 0.015) * 0.8 + _random.NextDouble() * 0.3;
    }

    private unsafe void CleanupResources()
    {
        Pause();
        
        if (_codecContext != null)
        {
            ffmpeg.avcodec_close(_codecContext);
            ffmpeg.avcodec_free_context(&_codecContext);
            _codecContext = null;
        }
        
        if (_formatContext != null)
        {
            ffmpeg.avformat_close_input(&_formatContext);
            _formatContext = null;
        }
        
        _videoStreamIndex = -1;
        CurrentFrame?.Dispose();
        CurrentFrame = null;
        CurrentFrameNumber = 0;
        TotalFrames = 0;
        Progress = 0;
        CurrentTime = TimeSpan.Zero;
        TotalTime = TimeSpan.Zero;
    }

    ~MainWindowViewModel()
    {
        CleanupResources();
    }
}
