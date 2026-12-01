using System.Runtime.InteropServices;
using Silk.NET.Core.Native;
using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.EXT;

namespace Engine
{
    public unsafe partial class VkContext : IDisposable
    {
        public Vk Vk { get; } = Vk.GetApi();
        public Device Device => device;

        private readonly Instance instance;
        private readonly DebugUtilsMessengerEXT debugUtilsMessenger;
        private readonly PhysicalDevice physicalDevice;
        private readonly Device device;
        private readonly CommandPool commandPool;
        private readonly Queue mainQueue;

        private readonly uint mainQueueIndex;

        private readonly ExtDebugUtils extDebugUtils;

        public VkContext()
        {
            //enable debugging features
            List<string> enabledInstanceExtensions = [ExtDebugUtils.ExtensionName];
            List<string> enabledLayers = ["VK_LAYER_KHRONOS_validation"];
            InstanceCreateFlags flags = InstanceCreateFlags.None;

            //check for iOS
            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                enabledInstanceExtensions.Add("VK_KHR_portability_enumeration");
                flags |= InstanceCreateFlags.EnumeratePortabilityBitKhr;
            }

            byte** pPEnabledLayers = (byte**)SilkMarshal.StringArrayToPtr(enabledLayers.ToArray());
            byte** pPEnabledInstanceExtensions = (byte**)SilkMarshal.StringArrayToPtr(enabledInstanceExtensions.ToArray());

            ApplicationInfo appInfo = new()
            {
                SType = StructureType.ApplicationInfo,
                ApiVersion = Vk.Version13 //Version 1.3
            };

            DebugUtilsMessengerCreateInfoEXT debugInfo = new()
            {
                SType = StructureType.DebugUtilsMessengerCreateInfoExt,
                MessageSeverity = DebugUtilsMessageSeverityFlagsEXT.ErrorBitExt |
                                  DebugUtilsMessageSeverityFlagsEXT.WarningBitExt,
                MessageType = DebugUtilsMessageTypeFlagsEXT.ValidationBitExt |
                              DebugUtilsMessageTypeFlagsEXT.PerformanceBitExt |
                              DebugUtilsMessageTypeFlagsEXT.DeviceAddressBindingBitExt,
                PfnUserCallback = (DebugUtilsMessengerCallbackFunctionEXT)DebugCallback
            };

            InstanceCreateInfo instanceInfo = new()
            {
                SType = StructureType.InstanceCreateInfo,
                Flags = flags,
                EnabledLayerCount = (uint)enabledLayers.Count,
                PpEnabledLayerNames = pPEnabledLayers,
                EnabledExtensionCount = (uint)enabledInstanceExtensions.Count,
                PpEnabledExtensionNames = pPEnabledInstanceExtensions,
                PApplicationInfo = &appInfo,
                PNext = &debugInfo
            };

            if (Vk.CreateInstance(ref instanceInfo, null, out instance) != Result.Success)
            {
                throw new Exception("Instance could not be created");
            }

            if (!Vk.TryGetInstanceExtension(instance, out extDebugUtils))
            {
                throw new Exception($"Could not get instance extension {ExtDebugUtils.ExtensionName}");
            }

            extDebugUtils.CreateDebugUtilsMessenger(instance, ref debugInfo, null, out debugUtilsMessenger);

            //select discrete gpu - if none is available use first device
            IReadOnlyCollection<PhysicalDevice>? devices = Vk.GetPhysicalDevices(instance);
            foreach (PhysicalDevice gpu in devices)
            {
                PhysicalDeviceProperties properties = Vk.GetPhysicalDeviceProperties(gpu);
                if (properties.DeviceType == PhysicalDeviceType.DiscreteGpu) physicalDevice = gpu;
            }

            if (physicalDevice.Handle == 0) physicalDevice = devices.First();
            PhysicalDeviceProperties deviceProps = Vk.GetPhysicalDeviceProperties(physicalDevice);
            Console.WriteLine(SilkMarshal.PtrToString((nint)deviceProps.DeviceName));

            List<string> enabledDeviceExtensions = []; //empty for now!
            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                enabledDeviceExtensions.Add("VK_KHR_portability_subset");
            byte** pPEnabledDeviceExtensions = (byte**)SilkMarshal.StringArrayToPtr(enabledDeviceExtensions.ToArray());

            float defaultPriority = 1.0f;
            uint queueFamilyCount = 0u;
            Vk.GetPhysicalDeviceQueueFamilyProperties(physicalDevice, ref queueFamilyCount, null);
            QueueFamilyProperties[] queueFamilies = new QueueFamilyProperties[queueFamilyCount];
            fixed (QueueFamilyProperties* pQueueFamilies = queueFamilies)
                Vk.GetPhysicalDeviceQueueFamilyProperties(physicalDevice, ref queueFamilyCount, pQueueFamilies);
            for (uint i = 0u; i < queueFamilies.Length; i++)
            {
                if (queueFamilies[i].QueueFlags.HasFlag(QueueFlags.GraphicsBit) ||
                    queueFamilies[i].QueueFlags.HasFlag(QueueFlags.ComputeBit))
                {
                    mainQueueIndex = i;
                    break;
                }
            }

            DeviceQueueCreateInfo queueCreateInfo = new()
            {
                SType = StructureType.DeviceQueueCreateInfo,
                QueueCount = 1,
                QueueFamilyIndex = mainQueueIndex,
                PQueuePriorities = &defaultPriority
            };

            DeviceCreateInfo deviceCreateInfo = new()
            {
                SType = StructureType.DeviceCreateInfo,
                EnabledLayerCount = (uint)enabledLayers.Count,
                PpEnabledLayerNames = pPEnabledLayers,
                EnabledExtensionCount = (uint)enabledDeviceExtensions.Count,
                PpEnabledExtensionNames = pPEnabledDeviceExtensions,
                QueueCreateInfoCount = 1,
                PQueueCreateInfos = &queueCreateInfo
            };

            if (Vk.CreateDevice(physicalDevice, ref deviceCreateInfo, null, out device) != Result.Success)
            {
                throw new Exception("Could not create device");
            }

            Vk.GetDeviceQueue(device, mainQueueIndex, 0, out mainQueue);

            SilkMarshal.Free((nint)pPEnabledLayers);
            SilkMarshal.Free((nint)pPEnabledInstanceExtensions);
            SilkMarshal.Free((nint)pPEnabledDeviceExtensions);

            CommandPoolCreateInfo poolInfo = new()
            {
                SType = StructureType.CommandPoolCreateInfo,
                QueueFamilyIndex = mainQueueIndex,
                Flags = CommandPoolCreateFlags.TransientBit | CommandPoolCreateFlags.ResetCommandBufferBit
            };
            if (Vk.CreateCommandPool(device, ref poolInfo, null, out commandPool) != Result.Success)
                throw new Exception("Could not create command pool");
        }

        private static uint DebugCallback(DebugUtilsMessageSeverityFlagsEXT severityFlags,
            DebugUtilsMessageTypeFlagsEXT messageTypeFlags,
            DebugUtilsMessengerCallbackDataEXT* pCallbackData,
            void* pUserData)
        {
            string? message = Marshal.PtrToStringAnsi((nint)pCallbackData->PMessage);
            Console.WriteLine($"[Vulkan]: {severityFlags}: {message}");
            return Vk.False;
        }

        public Result SubmitMainQueue(SubmitInfo submitInfo, Fence fence) =>
            Vk.QueueSubmit(mainQueue, 1, ref submitInfo, fence);

        public Result WaitForQueue() => Vk.QueueWaitIdle(mainQueue);

        public void Dispose()
        {
            Vk.DestroyCommandPool(device, commandPool, null);
            Vk.DestroyDevice(device, null);
            extDebugUtils.DestroyDebugUtilsMessenger(instance, debugUtilsMessenger, null);
            Vk.DestroyInstance(instance, null);
            Vk.Dispose();
            extDebugUtils.Dispose();
        }
    }
}