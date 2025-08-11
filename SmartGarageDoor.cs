using Oxide.Core.Plugins;
using System.Reflection;
using Rust;
using System.Linq;
using Oxide.Core;
using UnityEngine;
using System.Collections.Generic;

namespace Oxide.Plugins
{
    [Info("SmartGarageDoor", "Taz", "0.0.7")]
    [Description("Pivoter une porte de garage de 90° - Sur le sol ou le plafond")]

  public class SmartGarageDoor : RustPlugin
    {
		private const string ShortPrefabframe = "wall.frame";
		private const string GarageDoorShortframe ="wall.frame.garagedoor";
		private HashSet<ulong> protectedDoors = new HashSet<ulong>();
		private const bool DebugMod = false;

		
		
		void ProtectDoor(BaseEntity door)
		{
			if (DebugMod) UnityEngine.Debug.LogWarning($"[SmartGarageDoor] Protection {door.net.ID.Value}");
			if (door != null) protectedDoors.Add(door.net.ID.Value);
		}
		
		// Appelé après la destruction, pour enlever la protection
		
		void UnprotectDoor(BaseEntity door)
		{
			if (DebugMod) UnityEngine.Debug.LogWarning($"[SmartGarageDoor] Remove Protection {door.net.ID.Value}");
			if (door != null) protectedDoors.Remove(door.net.ID.Value);
		}
void PrintParentAndChildren(BaseEntity entity)
{
    if (entity == null)
    {
        Puts("Entité nulle.");
        return;
    }

    // Fonction locale pour récupérer l'ID ulong ou 0 si null
    ulong GetEntityId(BaseEntity e)
    {
        if (e?.net != null)
            return e.net.ID.Value;  // NetworkableId a une propriété ulong Value
        return 0;
    }

    // Parent
    if (entity.transform.parent != null)
    {
        var parentEntity = entity.transform.parent.GetComponent<BaseEntity>();
        if (parentEntity != null)
            Puts($"Parent de {entity.ShortPrefabName} ({GetEntityId(entity)}): {parentEntity.ShortPrefabName} ({GetEntityId(parentEntity)})");
        else
            Puts($"Parent de {entity.ShortPrefabName} ({GetEntityId(entity)}): Non-BaseEntity (ex: objet statique)");
    }
    else
    {
        Puts($"{entity.ShortPrefabName} ({GetEntityId(entity)}) n'a pas de parent.");
    }

    // Enfants
    int childCount = entity.children?.Count ?? 0;
    Puts($"Nombre d'enfants : {childCount}");
    for (int i = 0; i < childCount; i++)
    {
        var childTransform = entity.children[i];
        var childEntity = childTransform.GetComponent<BaseEntity>();
        if (childEntity != null)
            Puts($" - Enfant {i}: {childEntity.ShortPrefabName} ({GetEntityId(childEntity)})");
        else
            Puts($" - Enfant {i}: Non-BaseEntity (ex: objet statique)");
    }
}

void PrintEntityLinks(BaseEntity entity)
{
    if (entity == null)
    {
        Puts("Entité nulle.");
        return;
    }

    var links = entity.links;
    if (links == null || links.Count == 0)
    {
        Puts($"Aucun EntityLink pour {entity.ShortPrefabName} ({entity.net.ID})");
        return;
    }

    Puts($"Liens pour {entity.ShortPrefabName} ({entity.net.ID}):");

    foreach (var link in links)
    {
        foreach (var target in link.connections)
        {
            BaseEntity linkedEntity = target.owner;
            if (linkedEntity != null)
            {
                Puts($" - Lié à : {linkedEntity.ShortPrefabName} (ID {linkedEntity.net.ID}) via socket {link.name}");
            }
        }
    }
}

void PrintSupportingFoundations(BaseEntity entity)
{
    if (entity == null)
    {
        Puts("Entité nulle.");
        return;
    }

    var links = entity.links;
    if (links == null || links.Count == 0)
    {
        Puts($"Aucun lien détecté pour {entity.ShortPrefabName} ({entity.net.ID}).");
        return;
    }

    Puts($"Analyse des fondations liées à {entity.ShortPrefabName} ({entity.net.ID}):");

    foreach (var link in links)
    {
        foreach (var connection in link.connections)
        {
            var linkedEntity = connection.owner;
            if (linkedEntity == null) continue;

            if (linkedEntity.ShortPrefabName.StartsWith("foundation"))
            {
                Puts($" - Fondation liée : {linkedEntity.ShortPrefabName} (ID {linkedEntity.net.ID})");
            }
            else
            {
                Puts($" - Autre entité liée : {linkedEntity.ShortPrefabName} (ID {linkedEntity.net.ID}) via socket {link.name}");
            }
        }
    }
}

void DisconnectFromWall(BaseEntity door)
{
    var links = door?.GetField<List<EntityLink>>("links");
    if (links != null)
    {
        links.RemoveAll(link =>
            link.name.Contains("frame‑male") && // socket typique pour wall.frame.garagedoor
            link.connections.Any(conn => conn.owner?.ShortPrefabName == "wall.frame"));

        Puts($"[SmartGarageDoor] {links.Count} liens supprimés sur la porte {door.net.ID}");
    }

    door.SetParent(null);
    door.SendNetworkUpdateImmediate();
}

		
		private void OnHammerHit(BasePlayer player, HitInfo info)
        {
                                  
			if (DebugMod) UnityEngine.Debug.LogWarning($"[SmartGarageDoor] OnHammetHit");
			
			// Vérifie qu'une entité a été frappée
            if (info?.HitEntity == null) return;

			if (DebugMod) UnityEngine.Debug.LogWarning($"[SmartGarageDoor] TestEntity");
            // Vérifie que c'est une porte de garage
            var entity = info.HitEntity;
			if (DebugMod) UnityEngine.Debug.LogWarning($"[SmartGarageDoor] {entity.ShortPrefabName}");
			if (DebugMod) UnityEngine.Debug.LogWarning($"[SmartGarageDoor] {entity.net.ID}");
			if (DebugMod) UnityEngine.Debug.LogWarning($"[SmartGarageDoor] PrefabName {entity.PrefabName}");
			if ((!entity.ShortPrefabName.Contains(GarageDoorShortframe)) && (!entity.ShortPrefabName.Contains(ShortPrefabframe))) 
			{
				return;
			}
			PrintParentAndChildren(entity);
			PrintEntityLinks(entity);
			PrintSupportingFoundations(entity);
			
			
		    // Vérifie que le joueur peut construire ici
            if (!player.CanBuild()) return;
			if (DebugMod) UnityEngine.Debug.LogWarning($"[SmartGarageDoor] CanBuild");
			
            // Vérifie que le joueur est le propriétaire de la porte
            if (entity.OwnerID != player.userID) return;
			if (DebugMod) UnityEngine.Debug.LogWarning($"[SmartGarageDoor] OwnerID");
			
			
			var combatEntity = entity as BaseCombatEntity;
            if (combatEntity == null) return;
			if (DebugMod) UnityEngine.Debug.LogWarning($"[SmartGarageDoor] BaseCombatEntity {combatEntity.ShortPrefabName}");
			
            // Si la porte n’est pas à pleine santé, on laisse le marteau faire son job
            if (combatEntity.Health() < combatEntity.MaxHealth())
                return;
			if (DebugMod) UnityEngine.Debug.LogWarning($"[SmartGarageDoor] MaxHealth");			
			
			// Applique la rotation
			if (entity.ShortPrefabName.Contains(GarageDoorShortframe)) 
			{
				RotateGarageDoor(entity);
			} else 
			{		
				var DoorEntity = AunePorte(entity);
				if (DoorEntity == null) return;	
					
				Vector3 vLocalPosition = DoorEntity.transform.localPosition;
				Quaternion vLocalRotation = DoorEntity.transform.localRotation;
				Vector3 vWorldPosition = DoorEntity.transform.position;
				Quaternion vWorldRotation = DoorEntity.transform.rotation;
				
				Vector3 hitPos = info.HitPositionWorld;
				BuildingBlock wallframe = info?.HitEntity as BuildingBlock;
				if (wallframe != null) {
							
					if (AttachDoorToFoundationUnderWallframe(DoorEntity, wallframe)) {
						if (DebugMod) UnityEngine.Debug.LogWarning($"[SmartGarageDoor] Base Entity avant destruction {DoorEntity.net.ID}");		
						//ProtectDoor(DoorEntity);			
						//RotateGarageDoorWallframe(entity, hitPos);
						timer.Once(0.1f, () =>
						{
							if (wallframe != null && !wallframe.IsDestroyed && wallframe.blockDefinition != null)
								{
									wallframe.Kill();
								}
						});
					
						timer.Once(0.2f, () =>
						{
							
							DoorEntity.transform.localPosition = vLocalPosition;
							DoorEntity.transform.localRotation = vLocalRotation;
							DoorEntity.transform.position = vWorldPosition;
							DoorEntity.transform.rotation = vWorldRotation;
							DoorEntity.transform.hasChanged = true;
							DoorEntity.SendNetworkUpdateImmediate();						
						});
					//Debug.DrawLine(door.transform.position, door.transform.position + Vector3.up * 2f, Color.green, 3f);
					}	
				//UnprotectDoor(DoorEntity);
				return;
				}
			}
        }



     private void RotateGarageDoor(BaseEntity door)
	{
    if (door == null) return;
	
	Quaternion currentRotation = door.transform.rotation;
    Vector3 currentPosition = door.transform.position;
    // Calcul de la nouvelle rotation (ajoute +90° sur Y)
    Quaternion newRotation = currentRotation * Quaternion.Euler(90f, 0f, 0);

    // Calcul de l'offset de position dû à la rotation (centre pivot)
    Vector3 pivot = door.transform.position + door.transform.rotation * door.bounds.center;
    Vector3 offset = door.transform.position - pivot;
    Vector3 rotatedOffset = newRotation * Quaternion.Inverse(currentRotation) * offset;

    Vector3 newPosition = pivot + rotatedOffset;

    door.transform.SetPositionAndRotation(newPosition, newRotation);
	door.SendNetworkUpdateImmediate();
	
	var codeLock = GetCodeLockFromDoor(door);
	if (codeLock != null) {
        if (DebugMod) UnityEngine.Debug.LogWarning($"[SmartGarageDoor] CodeLock Detecté");
		Vector3 newLocalPosition = new Vector3(0f, 1.1f, 0.10f); // X = centre, Y = haut, Z = devant
		Quaternion newLocalRotation = Quaternion.Euler(0f, 0f, 0f); // Face à l'avant de la porte
		codeLock.transform.localPosition = newLocalPosition;
		codeLock.transform.localRotation = newLocalRotation;
		codeLock.SendNetworkUpdateImmediate();
	}

    if (door.children != null)
    {
        foreach (var child in door.children)
        {
          //  Debug.LogWarning($"[SmartGarageDoor] Child {child}.");
			//if (child is DoorController controller)
          //  {
          //      controller.transform.localPosition = new Vector3(0f, 2.6f, 0.05f); // ajustable
         //       controller.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
        //        controller.SendNetworkUpdateImmediate();

         //       if (DebugMod)
         //           Debug.LogWarning($"[SmartGarageDoor] DoorController repositionné après rotation.");
         //   }
		//	if (child is KeyLock keyLock)
			//{
		//		Vector3 newLocalPosition = new Vector3(0f, 1.1f, -0.1f);
		//		Quaternion newLocalRotation = Quaternion.Euler(0f, 0f, 0f);
		//		keyLock.transform.localPosition = newLocalPosition;
		//		keyLock.transform.localRotation = newLocalRotation;
		//		keyLock.SendNetworkUpdateImmediate();

		//		if (DebugMod)
			//		Debug.LogWarning($"[SmartGarageDoor] KeyLock déplacé après placement du Door Controller.");
			//}
					
        }
    }
	}
	
private bool AttachDoorToFoundationUnderWallframe(BaseEntity door, BuildingBlock wallframe)
{
    if (door == null || wallframe == null) return false;

    Vector3 framePos = wallframe.transform.position;

    // Point vertical au sol selon terrain
    float terrainY = TerrainMeta.HeightMap.GetHeight(framePos);
    Vector3 basePoint = new Vector3(framePos.x, framePos.y, framePos.z); // position réelle du wall.frame
    Vector3 groundPoint = new Vector3(framePos.x, terrainY, framePos.z); // position verticale au sol

    BaseEntity foundation = null;

    // Étape 1 : Raycast strictement vertical
    if (Physics.Raycast(basePoint, Vector3.down, out RaycastHit hit, 50f, Rust.Layers.Solid))
    {
        var hitEntity = hit.GetEntity();
        if (hitEntity != null && hitEntity.ShortPrefabName.StartsWith("foundation"))
        {
            foundation = hitEntity;
            if (DebugMod) UnityEngine.Debug.LogWarning($"[SmartGarageDoor] Fondation trouvée par raycast : {foundation.ShortPrefabName} ({foundation.net.ID})");
        }
    }

    // Étape 2 : Fallback Vis.Entities si raycast ne trouve rien
    if (foundation == null)
    {
        List<BaseEntity> candidates = new List<BaseEntity>();
        Vis.Entities(groundPoint, 1.5f, candidates, Rust.Layers.Solid);

        foundation = candidates
            .Where(e => e.ShortPrefabName.StartsWith("foundation"))
            .OrderBy(e => Mathf.Abs(e.transform.position.y - groundPoint.y))
            .ThenBy(e => Vector3.Distance(e.transform.position, groundPoint))
            .FirstOrDefault();

        if (foundation != null && DebugMod)
            UnityEngine.Debug.LogWarning($"[SmartGarageDoor] Fondation trouvée par fallback Vis.Entities : {foundation.ShortPrefabName} ({foundation.net.ID})");
    }

    // Si fondation trouvée, rattacher la porte
    if (foundation != null)
    {
        door.SetParent(null);
        door.transform.hasChanged = true;
        door.links.Clear();
        DisconnectFromWall(door);
        door.SendNetworkUpdateImmediate();

        door.SetParent(foundation);
        door.transform.localPosition = new Vector3(0f, 0.1f, 0f); // ajustable
        door.transform.localRotation = Quaternion.identity;
        door.SendNetworkUpdateImmediate();

        if (DebugMod)
            UnityEngine.Debug.LogWarning($"[SmartGarageDoor] Porte rattachée à la fondation {foundation.ShortPrefabName} ({foundation.net.ID})");
        
        return true;
    }
    else
    {
        if (DebugMod)
            UnityEngine.Debug.LogWarning($"[SmartGarageDoor] Aucune fondation détectée sous le wall.frame ({wallframe.net.ID})");
    }

    return false;
}
		
//	private void RotateGarageDoorWallframe(BaseEntity frame, Vector3 hitPosition)
//	{
  //  if (frame == null) return;

 //   Vector3 localHit = frame.transform.InverseTransformPoint(hitPosition);
 //   string zone = "Centre vide";

  //  if (localHit.y > 2.80f)
 //   {
     //   zone = "Barre supérieure (haut)";
 //   }
  //  else if (localHit.z < -1.3f)
 //   {
     //   zone = "Montant droit";
 //   }
  //  else if (localHit.z > 1.3f)
  //  {
  //      zone = "Montant gauche";
  //  }

  //  if (DebugMod)UnityEngine.Debug.LogWarning($"[SmartGarageDoor] Frappe détectée sur : {zone} (local pos: {localHit})");
//	}
  
  	private CodeLock GetCodeLockFromDoor(BaseEntity door)
	{
		if (door == null || door.children == null) return null;
	
		foreach (var child in door.children)
		{
			if (child is CodeLock codelock) 
			{
				if (DebugMod) UnityEngine.Debug.LogWarning($"[SmartGarageDoor] GetCodeLockFromDoor A un code Lock");
				return codelock;
			}
			//if (child is KeyLock keylock)
		}

		return null;
	}
	
	
	private BaseEntity AunePorte(BaseEntity wallFrame)
{
    if (wallFrame == null) return null;

    // Position centrale du wall.frame
    Vector3 framePosition = wallFrame.transform.position;
    Quaternion frameRotation = wallFrame.transform.rotation;

    // Taille approximative de la zone d'encastrement
    float searchRadius = 0.8f;
    List<BaseEntity> found = new List<BaseEntity>();

    Vis.Entities(framePosition, searchRadius, found);

    foreach (var entity in found)
    {
        if (entity == null || entity == wallFrame) continue;

        string prefab = entity.ShortPrefabName.ToLower();
		if (DebugMod) UnityEngine.Debug.LogWarning($"[SmartGarageDoor] Liste {entity.ShortPrefabName}");
		
        // 1. Vérifier que c’est une garage door uniquement
        if (!prefab.Contains(GarageDoorShortframe)) continue;
        if (DebugMod) UnityEngine.Debug.LogWarning($"[SmartGarageDoor] {entity} trouve");
			return entity; // 
    }
	if (DebugMod) UnityEngine.Debug.LogWarning($"[SmartGarageDoor] Pas de porte Trouvée");

    return null; 
}
	
	[ConsoleCommand("checkentity")]
private void CmdCheckEntity(ConsoleSystem.Arg arg)
{
    if (!arg.IsAdmin)
    {
        arg.ReplyWith("Permission refusée. Commande réservée aux administrateurs.");
        return;
    }

    if (arg.Args == null || arg.Args.Length != 1)
    {
        arg.ReplyWith("Usage : checkentity <entityID>");
        return;
    }

    if (!ulong.TryParse(arg.Args[0], out ulong entityID))
    {
        arg.ReplyWith("❌ ID invalide.");
        return;
    }

    BaseNetworkable entity = BaseNetworkable.serverEntities.Find(new NetworkableId(entityID));
    if (entity == null)
    {
        arg.ReplyWith($"❌ Entité avec ID {entityID} introuvable.");
        return;
    }

    BaseEntity baseEntity = entity as BaseEntity;
    if (baseEntity == null)
    {
        arg.ReplyWith($"✅ Entité trouvée (ID {entityID}) — mais ce n'est pas une BaseEntity.");
        return;
    }

    string prefab = baseEntity.ShortPrefabName;
    Vector3 pos = baseEntity.transform.position;
    BaseEntity parent = baseEntity.GetParentEntity();

    string response = $"✅ Entité trouvée : {prefab} (ID {entityID})\n" +
                      $"- Position : {pos}\n";

    if (parent != null)
    {
        response += $"- Parent : {parent.ShortPrefabName} (ID {parent.net.ID})";
    }
    else
    {
        response += "- Aucun parent.";
    }

    arg.ReplyWith(response);
}

//  private void GhostifyWallFrame(BaseEntity wallFrame)
//	{
  //  if (wallFrame == null) return;

 //   foreach (var renderer in wallFrame.GetComponentsInChildren<Renderer>(true))
 //       renderer.enabled = false;

 //   foreach (var collider in wallFrame.GetComponentsInChildren<Collider>(true))
 //       collider.enabled = false;

 //   StabilityEntity stability = wallFrame.GetComponent<StabilityEntity>();
//    if (stability != null)
  //      UnityEngine.Object.Destroy(stability);

 //   wallFrame.gameObject.layer = LayerMask.NameToLayer("Default");

 //   wallFrame.SetFlag(BaseEntity.Flags.Disabled, true);
 //   wallFrame.SendNetworkUpdateImmediate();
//	}
	
	
	}
	public static class EntityExtensions
			{
				public static T GetField<T>(this object obj, string fieldName)
				{
				var field = obj?.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
				return field != null ? (T)field.GetValue(obj) : default;
				}
		}
}