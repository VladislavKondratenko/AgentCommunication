using System.Runtime.InteropServices;

namespace AgentCommunication.Telegram.Secrets.Keychain;

/// <summary>Сигнатура CFDictionaryCreateMutable: чотири параметри задає система, а не ми (S13).</summary>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate nint CreateDictionaryFunction(nint allocator, nint capacity, nint keyCallbacks, nint valueCallbacks);
