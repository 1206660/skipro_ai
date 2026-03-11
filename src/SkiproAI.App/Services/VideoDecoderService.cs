using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using FFmpeg.AutoGen;
using SkiproAI.App.Models;

namespace SkiproAI.App.Services;

/// <summary>
/// FFmpeg视频解码服务实现
/// </summary>
public class VideoDecoderService : IVideoDecoderService
{
    public VideoDecoderService()
    {
        // 初始化FFmpeg
        ffmpeg.av_register_all();
        ffmpeg.avformat_network_init();
    }

    public unsafe Task<VideoSource> LoadVideoAsync(string filePath, string displayName)
    {
        var video = new VideoSource
        {
            FilePath = filePath,
            DisplayName = displayName
        };
        
        fixed (AVFormatContext** formatContextPtr = &video.FormatContext)
        {
            if (ffmpeg.avformat_open_input(formatContextPtr, filePath, null, null) != 0)
            {
                throw new InvalidOperationException("Could not open video file");
            }
        }

        if (ffmpeg.avformat_find_stream_info(video.FormatContext, null) < 0)
        {
            throw new InvalidOperationException("Could not find stream information");
        }

        // 查找视频流
        for (int i = 0; i < video.FormatContext->nb_streams; i++)
        {
            if (video.FormatContext->streams[i]->codecpar->codec_type == AVMediaType.AVMEDIA_TYPE_VIDEO)
            {
                video.VideoStreamIndex = i;
                break;
            }
        }

        if (video.VideoStreamIndex == -1)
        {
            throw new InvalidOperationException("Could not find video stream");
        }

        // 获取解码器参数
        var codecParams = video.FormatContext->streams[video.VideoStreamIndex]->codecpar;
        var codec = ffmpeg.avcodec_find_decoder(codecParams->codec_id);
        if (codec == null)
        {
            throw new InvalidOperationException("Unsupported codec");
        }

        // 创建解码器上下文
        video.CodecContext = ffmpeg.avcodec_alloc_context3(codec);
        if (ffmpeg.avcodec_parameters_to_context(video.CodecContext, codecParams) < 0)
        {
            throw new InvalidOperationException("Could not copy codec parameters");
        }

        if (ffmpeg.avcodec_open2(video.CodecContext, codec, null) < 0)
        {
            throw new InvalidOperationException("Could not open codec");
        }

        // 获取视频信息
        video.Width = codecParams->width;
        video.Height = codecParams->height;
        video.TotalFrames = (int)video.FormatContext->streams[video.VideoStreamIndex]->nb_frames;
        video.Fps = ffmpeg.av_q2d(video.FormatContext->streams[video.VideoStreamIndex]->r_frame_rate);
        video.TotalDuration = TimeSpan.FromSeconds(video.TotalFrames / video.Fps);
        
        // 初始化颜色转换上下文
        video.ConvertContext = ffmpeg.sws_getContext(
            video.Width, video.Height, video.CodecContext->pix_fmt,
            video.Width, video.Height, AVPixelFormat.AV_PIX_FMT_BGR24,
            ffmpeg.SWS_BILINEAR, null, null, null);
        
        // 分配RGB帧
        video.RgbFrame = ffmpeg.av_frame_alloc();
        int rgbBufferSize = ffmpeg.av_image_get_buffer_size(AVPixelFormat.AV_PIX_FMT_BGR24, video.Width, video.Height, 1);
        video.RgbBuffer = new byte[rgbBufferSize];
        
        fixed (byte* rgbBufferPtr = video.RgbBuffer)
        {
            ffmpeg.av_image_fill_arrays(
                video.RgbFrame->data, video.RgbFrame->linesize,
                rgbBufferPtr, AVPixelFormat.AV_PIX_FMT_BGR24,
                video.Width, video.Height, 1);
        }
        
        return Task.FromResult(video);
    }

    public async Task<Bitmap?> ReadFrameAsync(VideoSource video, int frameNumber)
    {
        if (frameNumber < 0 || frameNumber >= video.TotalFrames)
            return null;
            
        return await Task.Run(() =>
        {
            lock (video)
            {
                return ReadFrameInternal(video, frameNumber);
            }
        });
    }

    public async Task<Bitmap?> ReadNextFrameAsync(VideoSource video)
    {
        return await ReadFrameAsync(video, video.CurrentFrameNumber + 1);
    }

    public async Task<Bitmap?> ReadPreviousFrameAsync(VideoSource video)
    {
        return await ReadFrameAsync(video, video.CurrentFrameNumber - 1);
    }

    public async Task<Bitmap?> SeekToTimeAsync(VideoSource video, TimeSpan time)
    {
        var frameNumber = (int)(time.TotalSeconds * video.Fps);
        return await ReadFrameAsync(video, frameNumber);
    }

    public void UnloadVideo(VideoSource video)
    {
        video.Dispose();
    }

    private unsafe Bitmap? ReadFrameInternal(VideoSource video, int frameNumber)
    {
        if (video.CodecContext == null || video.FormatContext == null)
            return null;
        
        // 跳转到指定帧
        var stream = video.FormatContext->streams[video.VideoStreamIndex];
        var timestamp = (long)(frameNumber * stream->time_base.den / (stream->time_base.num * video.Fps));
        ffmpeg.av_seek_frame(video.FormatContext, video.VideoStreamIndex, timestamp, ffmpeg.AVSEEK_FLAG_BACKWARD);
        
        // 解码帧
        var packet = ffmpeg.av_packet_alloc();
        var frame = ffmpeg.av_frame_alloc();
        Bitmap? result = null;
        
        while (ffmpeg.av_read_frame(video.FormatContext, packet) >= 0)
        {
            if (packet->stream_index == video.VideoStreamIndex)
            {
                ffmpeg.avcodec_send_packet(video.CodecContext, packet);
                if (ffmpeg.avcodec_receive_frame(video.CodecContext, frame) == 0)
                {
                    // 转换为RGB
                    ffmpeg.sws_scale(
                        video.ConvertContext,
                        frame->data, frame->linesize, 0, video.Height,
                        video.RgbFrame->data, video.RgbFrame->linesize);
                    
                    // 创建Bitmap
                    result = new Bitmap(video.Width, video.Height, video.RgbFrame->linesize[0],
                        PixelFormat.Format24bppRgb, (IntPtr)video.RgbFrame->data[0]);
                    
                    video.CurrentFrame?.Dispose();
                    video.CurrentFrame = (Bitmap)result.Clone();
                    video.CurrentFrameNumber = frameNumber;
                    
                    break;
                }
            }
            ffmpeg.av_packet_unref(packet);
        }
        
        ffmpeg.av_frame_free(&frame);
        ffmpeg.av_packet_free(&packet);
        
        return result;
    }
}
