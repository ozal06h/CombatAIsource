using System;
using System.Reflection;
using UnityEngine;

namespace CombatAI.Compatibility;

public static class CameraDriverCompat
{
	public static float GetRootPosY(object cameraDriver)
	{
		if (cameraDriver == null)
		{
			return 30f;
		}
		Type t = cameraDriver.GetType();
		PropertyInfo p = t.GetProperty("rootPos", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null && p.GetValue(cameraDriver) is Vector3 vec)
		{
			return vec.y;
		}
		FieldInfo f = t.GetField("rootPos", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null && f.GetValue(cameraDriver) is Vector3 vec2)
		{
			return vec2.y;
		}
		return 30f;
	}
}
