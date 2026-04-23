using Microsoft.Extensions.DependencyInjection;
using TapSound.Application.Services;
using TapSound.UI.Bootstrap;

using var host = TapSoundHostFactory.Build(args);

if (!OperatingSystem.IsWindows())
{
	Console.WriteLine("TapSound Phase 1 berhasil dibootstrap, tetapi runtime audio/hotkey hanya didukung di Windows.");
	return;
}

var orchestrator = host.Services.GetRequiredService<AudioOrchestrator>();

await orchestrator.StartAsync();
Console.WriteLine("TapSound berjalan. Tekan Enter untuk keluar.");
Console.ReadLine();
await orchestrator.StopAsync();
