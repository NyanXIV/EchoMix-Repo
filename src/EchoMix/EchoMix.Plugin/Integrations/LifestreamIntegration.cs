using System;
using Dalamud.Plugin.Ipc;

namespace EchoMix.Plugin.Integrations;

public static class LifestreamIntegration
{
	private static ICallGateSubscriber<bool>? isBusySubscriber;

	private static ICallGateSubscriber<string, string, string, string, bool, bool, (string Name, int World, int City, int Ward, int PropertyType, int Plot, int Apartment, bool ApartmentSubdivision, bool AliasEnabled, string Alias)>? buildEntrySubscriber;

	private static ICallGateSubscriber<(string Name, int World, int City, int Ward, int PropertyType, int Plot, int Apartment, bool ApartmentSubdivision, bool AliasEnabled, string Alias), object>? goToHousingAddressSubscriber;

	private static void EnsureSubscribers()
	{
		if (isBusySubscriber == null)
		{
			isBusySubscriber = Plugin.PluginInterface.GetIpcSubscriber<bool>("Lifestream.IsBusy");
		}
		if (buildEntrySubscriber == null)
		{
			buildEntrySubscriber = Plugin.PluginInterface.GetIpcSubscriber<string, string, string, string, bool, bool, (string, int, int, int, int, int, int, bool, bool, string)>("Lifestream.BuildAddressBookEntry");
		}
		if (goToHousingAddressSubscriber == null)
		{
			goToHousingAddressSubscriber = Plugin.PluginInterface.GetIpcSubscriber<(string, int, int, int, int, int, int, bool, bool, string), object>("Lifestream.GoToHousingAddress");
		}
	}

	public static bool HasVisitableLocation(string? world, string? housingArea, string? ward, string? plot)
	{
		if (!string.IsNullOrWhiteSpace(world) && !string.IsNullOrWhiteSpace(housingArea) && !string.IsNullOrWhiteSpace(ward))
		{
			return !string.IsNullOrWhiteSpace(plot);
		}
		return false;
	}

	public static string? TryVisit(string world, string housingArea, string ward, string plot, bool isApartment = false, bool isSubdivision = false)
	{
		try
		{
			EnsureSubscribers();
			if (isBusySubscriber.InvokeFunc())
			{
				return "Lifestream is busy with another travel request - try again in a moment.";
			}
			(string, int, int, int, int, int, int, bool, bool, string) entry = buildEntrySubscriber.InvokeFunc(world, housingArea, ward, plot, isApartment, isSubdivision);
			goToHousingAddressSubscriber.InvokeAction(entry);
			return null;
		}
		catch (Exception)
		{
			return "Couldn't reach Lifestream - install it from the NightmareXIV plugin repo to enable one-click Visit.";
		}
	}
}
