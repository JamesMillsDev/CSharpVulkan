using System;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using Engine;
using Silk.NET.Vulkan;

namespace Game.UI.ViewModels
{
    public unsafe partial class MainViewModel : ObservableObject, IDisposable
    {
        [ObservableProperty] private WriteableBitmap image;

        private readonly VkContext context = (Application.Current as App)!.vkContext;

        private readonly DescriptorPool descriptorPool;
        private readonly DescriptorSet descriptorSet;
        private readonly DescriptorSetLayout setLayout;
        private readonly PipelineLayout pipelineLayout;
        private readonly Pipeline pipeline;

        private readonly CommandBuffer cmd;

        private readonly VkImage vkImage;
        private readonly VkBuffer vkBuffer;

        private readonly void* mappedData;
    
        public MainViewModel()
        {
            //pipeline creation
            DescriptorPoolSize[] poolSizes = [new() {Type = DescriptorType.StorageImage, DescriptorCount = 1000}];
            descriptorPool = context.CreateDescriptorPool(poolSizes);
            DescriptorSetLayoutBinding binding = new DescriptorSetLayoutBinding
            {
                Binding = 0,
                DescriptorCount = 1,
                DescriptorType = DescriptorType.StorageImage,
                StageFlags = ShaderStageFlags.ComputeBit
            };
            setLayout = context.CreateDescriptorSetLayout([binding]);
            descriptorSet = context.AllocateDescriptorSet(descriptorPool, setLayout);

            ShaderModule shaderModule = context.LoadShaderModule("./assets/shaders/raytracing.comp.spv");
            pipelineLayout = context.CreatePipelineLayout(setLayout);
            pipeline = context.CreateComputePipeline(pipelineLayout, shaderModule);
            uint sz = 2000u;
            //image creation
            vkImage = new VkImage(context, sz, sz, Format.B8G8R8A8Unorm,ImageUsageFlags.StorageBit | ImageUsageFlags.TransferDstBit | ImageUsageFlags.TransferSrcBit);
            vkImage.TransitionLayoutImmediate(ImageLayout.General);
            context.UpdateDescriptorSetImage(ref descriptorSet, vkImage.GetImageInfo(), DescriptorType.StorageImage, 0);

            image = new WriteableBitmap(new PixelSize((int) sz, (int) sz), new Vector(96, 96), PixelFormat.Bgra8888);
        
            //we don't need it anymore
            context.DestroyShaderModule(shaderModule);
            cmd = context.AllocateCommandBuffer();
            vkBuffer = new VkBuffer(context, vkImage.width * vkImage.height * 4, BufferUsageFlags.TransferDstBit,
                MemoryPropertyFlags.HostCachedBit | MemoryPropertyFlags.HostCoherentBit |
                MemoryPropertyFlags.HostVisibleBit);
            vkBuffer.Map(ref mappedData);
        }
        public void Dispose()
        {
            vkBuffer.Unmap();
            context.DestroyDescriptorPool(descriptorPool);
            context.DestroyDescriptorSetLayout(setLayout);
            context.DestroyPipelineLayout(pipelineLayout);
            context.DestroyPipeline(pipeline);
            image.Dispose();
            GC.SuppressFinalize(this);
        }
    
        public void Render()
        {
            //execute compute shader
            context.BeginCommandBuffer(cmd);
            vkImage.TransitionLayout(cmd, ImageLayout.General);
            context.BindComputePipeline(cmd, pipeline);
            context.BindComputeDescriptorSet(cmd, descriptorSet, pipelineLayout);
            context.Dispatch(cmd, vkImage.width/32, vkImage.height/32, 1);
            vkImage.TransitionLayout(cmd, ImageLayout.TransferSrcOptimal);
            vkImage.CopyToBuffer(cmd, vkBuffer.buffer);
            context.EndCommandBuffer(cmd);
            context.WaitForQueue();
        
            using ILockedFramebuffer buffer = image.Lock();
            uint size = vkImage.width * vkImage.height * 4;
            System.Buffer.MemoryCopy(mappedData, (void*) buffer.Address, size, size);
        }
    }
}