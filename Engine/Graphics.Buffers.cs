using Engine.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace Engine
{
    using Vortice.Direct3D11;
    using Format = Vortice.DXGI.Format;

    /// <summary>
    /// Graphic buffers management
    /// </summary>
    public sealed partial class Graphics
    {
        /// <summary>
        /// Creates a vertex buffer
        /// </summary>
        /// <param name="name">Buffer name</param>
        /// <param name="sizeInBytes">Buffer size in bytes</param>
        /// <param name="dynamic">Dynamic or Inmutable</param>
        /// <returns>Returns created buffer initialized with the specified data</returns>
        public EngineBuffer CreateVertexBuffer(string name, uint sizeInBytes, bool dynamic)
        {
            return CreateBuffer(
                name,
                sizeInBytes,
                dynamic ? EngineResourceUsage.Dynamic : EngineResourceUsage.Immutable,
                EngineBinds.VertexBuffer,
                dynamic ? EngineCpuAccess.Write : EngineCpuAccess.None);
        }
        /// <summary>
        /// Creates a vertex buffer
        /// </summary>
        /// <typeparam name="T">Data type</typeparam>
        /// <param name="name">Buffer name</param>
        /// <param name="data">Data to write in the buffer</param>
        /// <param name="dynamic">Dynamic or Inmutable</param>
        /// <returns>Returns created buffer initialized with the specified data</returns>
        public EngineBuffer CreateVertexBuffer<T>(string name, IEnumerable<T> data, bool dynamic)
            where T : unmanaged
        {
            return CreateBuffer(
                name,
                data,
                dynamic ? EngineResourceUsage.Dynamic : EngineResourceUsage.Immutable,
                EngineBinds.VertexBuffer,
                dynamic ? EngineCpuAccess.Write : EngineCpuAccess.None);
        }

        /// <summary>
        /// Creates an index buffer
        /// </summary>
        /// <typeparam name="T">Data type</typeparam>
        /// <param name="name">Buffer name</param>
        /// <param name="data">Data to write in the buffer</param>
        /// <returns>Returns created buffer initialized with the specified data</returns>
        /// <param name="dynamic">Dynamic or Inmutable buffers</param>
        public EngineBuffer CreateIndexBuffer<T>(string name, IEnumerable<T> data, bool dynamic)
            where T : unmanaged
        {
            return CreateBuffer(
                name,
                data,
                dynamic ? EngineResourceUsage.Dynamic : EngineResourceUsage.Immutable,
                EngineBinds.IndexBuffer,
                dynamic ? EngineCpuAccess.Write : EngineCpuAccess.None);
        }

        /// <summary>
        /// Creates a stream-out buffer
        /// </summary>
        /// <typeparam name="T">Data type</typeparam>
        /// <param name="name">Buffer name</param>
        /// <param name="data">Data to write in the buffer</param>
        /// <returns>Returns created buffer initialized with the specified data</returns>
        public EngineBuffer CreateStreamOutBuffer<T>(string name, IEnumerable<T> data)
            where T : unmanaged
        {
            return CreateBuffer(
                name,
                data,
                EngineResourceUsage.Default,
                EngineBinds.VertexBuffer | EngineBinds.StreamOutput,
                EngineCpuAccess.None);
        }
        /// <summary>
        /// Creates a stream-out buffer
        /// </summary>
        /// <param name="name">Buffer name</param>
        /// <param name="sizeInBytes">Buffer size in bytes</param>
        /// <returns>Returns created buffer initialized with the specified data</returns>
        public EngineBuffer CreateStreamOutBuffer(string name, uint sizeInBytes)
        {
            return CreateBuffer(
                name,
                sizeInBytes,
                EngineResourceUsage.Default,
                EngineBinds.VertexBuffer | EngineBinds.StreamOutput,
                EngineCpuAccess.None);
        }
        /// <summary>
        /// Creates a stream-out buffer
        /// </summary>
        /// <typeparam name="T">Data type</typeparam>
        /// <param name="name">Buffer name</param>
        /// <param name="length">Buffer length</param>
        /// <returns>Returns created buffer initialized with the specified data</returns>
        public EngineBuffer CreateStreamOutBuffer<T>(string name, uint length)
            where T : unmanaged
        {
            return CreateBuffer<T>(
                name,
                length,
                EngineResourceUsage.Default,
                EngineBinds.VertexBuffer | EngineBinds.StreamOutput,
                EngineCpuAccess.None);
        }

        /// <summary>
        /// Creates a constant buffer for the specified data type
        /// </summary>
        /// <typeparam name="T">Data type</typeparam>
        /// <param name="name">Buffer name</param>
        /// <returns>Returns created buffer</returns>
        public EngineBuffer CreateConstantBuffer<T>(string name)
            where T : struct, IBufferData
        {
            uint sizeInBytes = (uint)Marshal.SizeOf<T>();
            sizeInBytes = sizeInBytes / 16 * 16;

            ResourceUsage usage = ResourceUsage.Default;
            BindFlags binding = BindFlags.ConstantBuffer;

            FrameCounters.RegBuffer<T>(name, (int)usage, (int)binding, sizeInBytes, 1);

            var description = new BufferDescription()
            {
                Usage = usage,
                ByteWidth = sizeInBytes,
                BindFlags = binding,
                CPUAccessFlags = CpuAccessFlags.None,
                MiscFlags = ResourceOptionFlags.None,
                StructureByteStride = 0,
            };

            var res = device.CreateBuffer(description, null, out var buffer);
            if (res.Failure)
            {
                throw new EngineException(res.ToString());
            }

            return new EngineBuffer(name, buffer, sizeInBytes);
        }

        /// <summary>
        /// Creates a buffer for the specified data type
        /// </summary>
        /// <param name="name">Buffer name</param>
        /// <param name="sizeInBytes">Buffer size in bytes</param>
        /// <param name="usage">Resource usage</param>
        /// <param name="binding">Binding</param>
        /// <param name="access">Cpu access</param>
        /// <returns>Returns created buffer</returns>
        public EngineBuffer CreateBuffer(string name, uint sizeInBytes, EngineResourceUsage usage, EngineBinds binding, EngineCpuAccess access)
        {
            if (sizeInBytes == 0)
            {
                return null;
            }

            FrameCounters.RegBuffer(name, (int)usage, (int)binding, sizeInBytes, sizeInBytes);

            var description = new BufferDescription()
            {
                Usage = (ResourceUsage)usage,
                ByteWidth = sizeInBytes,
                BindFlags = (BindFlags)binding,
                CPUAccessFlags = (CpuAccessFlags)access,
                MiscFlags = ResourceOptionFlags.None,
                StructureByteStride = 0,
            };

            var res = device.CreateBuffer(description, null, out var buffer);
            if (res.Failure)
            {
                throw new EngineException(res.ToString());
            }

            return new EngineBuffer(name, buffer, sizeInBytes);
        }
        /// <summary>
        /// Creates a buffer for the specified data type
        /// </summary>
        /// <typeparam name="T">Data type</typeparam>
        /// <param name="name">Buffer name</param>
        /// <param name="length">Buffer length</param>
        /// <param name="usage">Resource usage</param>
        /// <param name="binding">Binding</param>
        /// <param name="access">Cpu access</param>
        /// <returns>Returns created buffer</returns>
        public EngineBuffer CreateBuffer<T>(string name, uint length, EngineResourceUsage usage, EngineBinds binding, EngineCpuAccess access)
            where T : unmanaged
        {
            uint sizeInBytes = (uint)Marshal.SizeOf<T>() * length;
            if (sizeInBytes == 0)
            {
                return null;
            }

            FrameCounters.RegBuffer<T>(name, (int)usage, (int)binding, sizeInBytes, length);

            var description = new BufferDescription()
            {
                Usage = (ResourceUsage)usage,
                ByteWidth = sizeInBytes,
                BindFlags = (BindFlags)binding,
                CPUAccessFlags = (CpuAccessFlags)access,
                MiscFlags = ResourceOptionFlags.None,
                StructureByteStride = 0,
            };

            var res = device.CreateBuffer(description, null, out var buffer);
            if (res.Failure)
            {
                throw new EngineException(res.ToString());
            }

            return new EngineBuffer(name, buffer, sizeInBytes);
        }
        /// <summary>
        /// Creates a buffer for the specified data type
        /// </summary>
        /// <typeparam name="T">Data type</typeparam>
        /// <param name="name">Buffer name</param>
        /// <param name="data">Data</param>
        /// <param name="usage">Resource usage</param>
        /// <param name="binding">Binding</param>
        /// <param name="access">Cpu access</param>
        /// <returns>Returns created buffer initialized with the specified data</returns>
        public EngineBuffer CreateBuffer<T>(string name, IEnumerable<T> values, EngineResourceUsage usage, EngineBinds binding, EngineCpuAccess access, uint structureByteStride = 0)
            where T : unmanaged
        {
            if (!values.Any())
            {
                return null;
            }

            var buffer = CreateWithSubresource(
                name, values,
                (ResourceUsage)usage, (BindFlags)binding, (CpuAccessFlags)access,
                (desc, data) =>
                {
                    var res = device.CreateBuffer(desc, data, out var b);
                    if (res.Failure)
                    {
                        throw new EngineException(res.ToString());
                    }
                    return b;
                },
                structureByteStride,
                out var sizeInBytes);

            buffer.DebugName = name;

            return new EngineBuffer(name, buffer, sizeInBytes);
        }
        /// <summary>
        /// Creates a populated resource using a callback function
        /// </summary>
        /// <typeparam name="T">Data type</typeparam>
        /// <typeparam name="TResource">Resource type</typeparam>
        /// <param name="name">Resource name</param>
        /// <param name="values">Data values</param>
        /// <param name="usage">Resource usage</param>
        /// <param name="binding">Data binding</param>
        /// <param name="access">CPU access flags</param>
        /// <param name="createResourceFunc">Callback</param>
        /// <returns>Returns the created resource</returns>
        private static unsafe TResource CreateWithSubresource<T, TResource>(
            string name, IEnumerable<T> values, ResourceUsage usage, BindFlags binding, CpuAccessFlags access,
            Func<BufferDescription, SubresourceData, TResource> createResourceFunc,
            uint structureByteStride,
            out uint byteWidth)
            where T : unmanaged
        {
            uint length;
            T[] array;

            if (values is T[] sourceArray)
            {
                length = checked((uint)sourceArray.Length);
                array = sourceArray;
            }
            else if (values is ICollection<T> collection)
            {
                length = checked((uint)collection.Count);
                array = new T[length];
                collection.CopyTo(array, 0);
            }
            else
            {
                length = checked((uint)values.Count());
                array = new T[length];

                int index = 0;
                foreach (T value in values)
                {
                    array[index++] = value;
                }
            }

            uint sizeInBytes = (uint)Marshal.SizeOf<T>() * length;

            var desc = new BufferDescription()
            {
                Usage = usage,
                ByteWidth = sizeInBytes,
                BindFlags = binding,
                CPUAccessFlags = access,
                MiscFlags = structureByteStride != 0 ? ResourceOptionFlags.BufferStructured : ResourceOptionFlags.None,
                StructureByteStride = structureByteStride,
            };

            FrameCounters.RegBuffer<T>(name, (int)usage, (int)binding, sizeInBytes, length);

            byteWidth = sizeInBytes;

            fixed (T* ptr = array)
            {
                var srData = new SubresourceData()
                {
                    DataPointer = (IntPtr)ptr,
                    //A buffer holds a single row, so the pitch is the whole payload and not a multiple of it
                    RowPitch = sizeInBytes,
                    SlicePitch = sizeInBytes
                };

                return createResourceFunc(desc, srData);
            }
        }

        /// <summary>
        /// Creates an unordered access view for the specified buffer
        /// </summary>
        /// <param name="name">View name</param>
        /// <param name="buffer">Buffer</param>
        /// <param name="format">Buffer format</param>
        /// <param name="numElements">Number of elements</param>
        /// <returns>Returns the created unordered access view</returns>
        public EngineUnorderedAccessView CreateUnorderedAccessView(string name, EngineBuffer buffer, Format format, uint numElements)
        {
            if (buffer == null)
            {
                return null;
            }

            var resource = buffer.GetBuffer();

            var description = new UnorderedAccessViewDescription(resource, format, 0, numElements, BufferUnorderedAccessViewFlags.None);

            var uav = device.CreateUnorderedAccessView(resource, description);

            return new EngineUnorderedAccessView(name, uav);
        }

        /// <summary>
        /// Creates a shader resource view for the specified buffer as a structured buffer
        /// </summary>
        /// <typeparam name="T">Data type</typeparam>
        /// <param name="name">View name</param>
        /// <param name="values">Data</param>
        /// <returns>Returns the created shader resource view, or null when there is no data</returns>
        public EngineShaderResourceView CreateStructuredBufferResourceView<T>(string name, IEnumerable<T> values)
            where T : unmanaged
        {
            uint elementWidth = (uint)Marshal.SizeOf<T>();

            var buffer = CreateBuffer(name, values, EngineResourceUsage.Immutable, EngineBinds.ShaderResource, EngineCpuAccess.None, elementWidth);
            if (buffer == null)
            {
                return null;
            }

            var resource = buffer.GetBuffer();

            var description = new ShaderResourceViewDescription
            {
                ViewDimension = Vortice.Direct3D.ShaderResourceViewDimension.Buffer,
                Buffer = new BufferShaderResourceView
                {
                    FirstElement = 0,
                    NumElements = buffer.Size / elementWidth,
                },
            };

            var srv = device.CreateShaderResourceView(resource, description);
            if (srv == null)
            {
                buffer.Dispose();
                return null;
            }

            return new EngineShaderResourceView(name, srv);
        }
    }
}
