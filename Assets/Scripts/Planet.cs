using System.Collections.Generic;
using UnityEngine;
using static System.Math;

public class Planet : MonoBehaviour
{
    [SerializeField] private OrbitingBody planetSO;
    [SerializeField] private Transform prefabTransform;

    private List<OrbitingBody> otherPlanets = new List<OrbitingBody>();
    private OrbitingBody earth;
    private float sunGravitationalParameter = 0.0002959122f;
    private double E;
    private float angularDiameter; //w radianach

    private void Start()
    {
        earth = GetPlanetSO("Earth");
        otherPlanets.Add(GetPlanetSO("Mercury"));
        otherPlanets.Add(GetPlanetSO("Venus"));
        otherPlanets.Add(earth);
        otherPlanets.Add(GetPlanetSO("Mars"));
        otherPlanets.Add(GetPlanetSO("Jupiter"));
        otherPlanets.Add(GetPlanetSO("Saturn"));
        otherPlanets.Add(GetPlanetSO("Uranus"));
        otherPlanets.Add(GetPlanetSO("Neptune"));
        otherPlanets.Remove(planetSO);

        Vector3 dir = GetPlanetDir();
        transform.rotation = Quaternion.LookRotation(dir);
        prefabTransform.localScale = 2 * Vector3.Distance(prefabTransform.position, Vector3.zero) * Mathf.Tan(angularDiameter / 2) * Vector3.one;
    }
    private void FixedUpdate()
    {
        Vector3 dir = GetPlanetDir();
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 0.0065f);
        prefabTransform.localScale = 2 * Vector3.Distance(prefabTransform.position, Vector3.zero) * Mathf.Tan(angularDiameter / 2) * Vector3.one;
    }
    private static Vector3 RotateVectorToEcliptic(Vector3 vector, OrbitingBody planet)
    {
        double cosO = Cos(planet.OMEGA);
        double sinO = Sin(planet.OMEGA);
        double cosw = Cos(planet.omega);
        double sinw = Sin(planet.omega);
        double cosi = Cos(planet.i);
        double sini = Sin(planet.i);

        double x = (cosO * cosw - sinO * sinw * cosi) * vector.x + (-cosO * sinw - sinO * cosw * cosi) * vector.y;
        double y = (sinO * cosw + cosO * sinw * cosi) * vector.x + (-sinO * sinw + cosO * cosw * cosi) * vector.y;
        double z = (sini * sinw * vector.x) + (sini * cosw * vector.y);

        return new Vector3((float)x, (float)y, (float)z);
    }

    private Vector3 GetHeliocentricPosition(OrbitingBody planet)
    {
        double M = planet.M0 + planet.n * Astrotime.GetDaysFromJ2000();
        M = M % (2 * PI);

        E = M;
        for (int i = 0; i < 4; i++)
        {
            E = E - (E - planet.e * Sin(E) - M) / (1 - planet.e * Cos(E));
        }

        planet.r = planet.a * (1 - planet.e * Cos(E));

        Vector3 flatOrbitPos = new Vector3();
        flatOrbitPos.x = (float)(planet.a * (Cos(E) - planet.e));
        flatOrbitPos.y = (float)(planet.a * Sqrt(1 - planet.e * planet.e) * Sin(E));
        Vector3 orbitPos = RotateVectorToEcliptic(flatOrbitPos, planet);

        Vector3 flatVelocityVec = new Vector3();
        flatVelocityVec.x = (float)(-((planet.a * planet.n * Sin(E)) / (1 - planet.e * Cos(E))));
        flatVelocityVec.y = (float)((planet.a * planet.n * Sqrt(1 - planet.e * planet.e) * Cos(E)) / (1 - planet.e * Cos(E)));
        Vector3 velocityVector = RotateVectorToEcliptic(flatVelocityVec, planet);

        return orbitPos;
    }

    public Vector3 GetPlanetDir()
    {
        Vector3 orbitPos = GetHeliocentricPosition(planetSO);

        Vector3 sunGravitatonalAcceleration = -sunGravitationalParameter * orbitPos / (float)Pow(planetSO.r, 3);

        Vector3 totalOtherPlanetsAcceleration = new Vector3();
        foreach (OrbitingBody otherPlanet in otherPlanets)
        {
            totalOtherPlanetsAcceleration += (float)otherPlanet.gp * (GetHeliocentricPosition(otherPlanet) - orbitPos) / (float)(Pow((GetHeliocentricPosition(otherPlanet) - orbitPos).magnitude, 3));
        }

        Vector3 totalAcceleration = sunGravitatonalAcceleration + totalOtherPlanetsAcceleration;

        Vector3 geocentricDir = orbitPos - GetHeliocentricPosition(earth);

        float epsilon = 23.439281f * Mathf.Deg2Rad;

        float y = geocentricDir.y * Mathf.Cos(epsilon) - geocentricDir.z * Mathf.Sin(epsilon);
        float z = geocentricDir.y * Mathf.Sin(epsilon) + geocentricDir.z * Mathf.Cos(epsilon);

        geocentricDir.y = y;
        geocentricDir.z = z;

        float lat = (float)Player.lat * Mathf.Deg2Rad;

        float earthRadius = 6371f;
        float xObs = earthRadius * Mathf.Cos(lat) * Mathf.Cos((float)Astrotime.GetLST());
        float yObs = earthRadius * Mathf.Cos(lat) * Mathf.Sin((float)Astrotime.GetLST());
        float zObs = earthRadius * Mathf.Sin(lat);

        Vector3 observerPos = new Vector3(xObs / 149597870.7f, yObs / 149597870.7f, zObs / 149597870.7f);
        Vector3 topocentricDir = geocentricDir - observerPos;

        //w AU
        float distanceFromEarth = topocentricDir.magnitude;

        float RA = Mathf.Atan2(topocentricDir.y, topocentricDir.x);
        RA = (RA + 2 * Mathf.PI) % (2 * Mathf.PI);
        float DEC = Mathf.Asin(topocentricDir.z / distanceFromEarth);

        float HA = (float)Astrotime.GetLST() - RA;
        HA = Mathf.Repeat(HA + Mathf.PI, 2 * Mathf.PI) - Mathf.PI;

        float ALT = Mathf.Asin(Mathf.Sin(lat) * Mathf.Sin(DEC) + Mathf.Cos(lat) * Mathf.Cos(DEC) * Mathf.Cos(HA));
        ALT = Mathf.Clamp(ALT, -Mathf.PI / 2, Mathf.PI / 2);
        float AZ = Mathf.Atan2(-Mathf.Sin(HA), Mathf.Cos(lat) * Mathf.Tan(DEC) - Mathf.Sin(lat) * Mathf.Cos(HA));
        AZ = (AZ + 2 * Mathf.PI) % (2 * Mathf.PI);

        Vector3 dir = new Vector3(-Mathf.Cos(ALT) * Mathf.Cos(AZ), Mathf.Sin(ALT), Mathf.Cos(ALT) * Mathf.Sin(AZ));

        angularDiameter = 2 * Mathf.Atan((float)(planetSO.radius / distanceFromEarth / 149597870.7f));

        return dir.normalized;
    }

    public float GetPhase()
    {
        Vector3 sunPos = Vector3.zero;
        Vector3 planetPos = GetHeliocentricPosition(planetSO);
        Vector3 earthPos = GetHeliocentricPosition(earth);

        Vector3 vecToSun = sunPos - planetPos;
        Vector3 vecToEarth = earthPos - planetPos;

        float phaseAngle = Vector3.Angle(vecToSun, vecToEarth);
        float phase = (1 + Mathf.Cos(phaseAngle * Mathf.Deg2Rad)) / 2;

        Vector3 phaseSide = vecToSun - Vector3.Dot(vecToSun, vecToEarth) * vecToEarth;

        return phase;
    }

    public static OrbitingBody GetPlanetSO(string name)
    {
        return Resources.Load<OrbitingBody>($"Scriptable_objects/{name}");
    }
}