using BossChecklist.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.UI;
using Terraria.UI;
using Terraria.UI.Chat;

namespace BossChecklist.UIElements
{
	// TODO: investigate DD event problem: complete dd1, dd2 and 3 are checked off. -> vanilla bug.
	class UIBossCheckbox : UIElement {
		internal UICheckbox checkbox;
		internal UIHoverImageButton moreInfo;
		internal bool expanded;
		internal EntryInfo boss;
		private float descriptionHeight = 18;
		private int bossIndex { get; }

		public UIBossCheckbox(EntryInfo boss) {
			this.boss = boss;
			Width = StyleDimension.Fill;
			Height.Pixels = 15;

			checkbox = new UICheckbox(boss.progression, boss.DisplayName, 1f, false);
			if (boss.type == EntryType.Event)
				checkbox.TextColor = Color.MediumPurple;
			if (boss.type == EntryType.MiniBoss)
				checkbox.TextColor = Color.CornflowerBlue;
			if (boss.hidden)
				checkbox.TextColor = Color.DarkGreen;
			checkbox.Selected = boss.downed();
			//checkbox.spawnItemID = boss.spawnItemID;
			Append(checkbox);

			moreInfo = new UIHoverImageButton(ModContent.Request<Texture2D>("BossChecklist/UIElements/info", ReLogic.Content.AssetRequestMode.ImmediateLoad), "More Info");
			moreInfo.Left.Set(-24, 1f);
			moreInfo.SetVisibility(1f, 0.7f);
			moreInfo.OnLeftClick += MoreInfo_OnClick;
			bossIndex = boss.GetIndex;

			OnLeftClick += Box_OnClick;
		}

		private void MoreInfo_OnClick(UIMouseEvent evt, UIElement listeningElement) {
			BossLogSystem.Instance.BossLog.ToggleBossLog(true);
			BossLogSystem.Instance.BossLog.PageNum = bossIndex;
		}

		private void Box_OnClick(UIMouseEvent evt, UIElement listeningElement) {
			if (evt.Target == moreInfo)
				return;
			if (Main.keyState.IsKeyDown(Keys.LeftAlt) || Main.keyState.IsKeyDown(Keys.RightAlt)) {
				boss.hidden = !boss.hidden;
				if (boss.hidden)
					BossLogSystem.HiddenEntries.Add(boss.Key);
				else
					BossLogSystem.HiddenEntries.Remove(boss.Key);
				BossLogSystem.Instance.bossChecklistUI.UpdateCheckboxes();
				if (BossChecklist.BossLogConfig.HideUnavailable) {
					BossLogSystem.Instance.BossLog.PageNum = BossLogUI.Page_TableOfContents;
				}
				if (Main.netMode == NetmodeID.MultiplayerClient) {
					ModPacket packet = BossChecklist.instance.GetPacket();
					packet.Write((byte)PacketMessageType.RequestHideBoss);
					packet.Write(boss.Key);
					packet.Write(boss.hidden);
					packet.Send();
				}
				return;
			}

			UIBossCheckbox clicked = listeningElement as UIBossCheckbox;
			foreach (var item in BossLogSystem.Instance.bossChecklistUI.checklistList._items) {
				UIBossCheckbox box = (item as UIBossCheckbox);
				if (box != clicked) {
					box.expanded = false;
					box.AddOrRemoveChild(box.moreInfo, box.expanded);
					box.Height.Pixels = 15;
					box.Recalculate();
				}
			}

			expanded = !expanded;
			PostExpand();
		}

		internal void PostExpand() {
			this.AddOrRemoveChild(moreInfo, expanded);
			Height.Pixels = expanded ? 15 + descriptionHeight : 15;
			Recalculate();
		}

		public override int CompareTo(object obj) {
			UIBossCheckbox other = obj as UIBossCheckbox;
			return boss.progression.CompareTo(other.boss.progression);
		}

		const float infoScaleX = 1f;
		const float infoScaleY = 1f;
		protected override void DrawSelf(SpriteBatch spriteBatch) {
			base.DrawSelf(spriteBatch);

			Rectangle hitbox = GetInnerDimensions().ToRectangle();
			//Main.spriteBatch.Draw(Main.magicPixel, hitbox, Color.Red * 0.6f);

			if (expanded) {
				string info = boss.DisplaySpawnInfo;
				List<TextSnippet> textSnippets = ChatManager.ParseMessage(info, Color.White);
				ChatManager.ConvertNormalSnippets(textSnippets);
				List<PositionedSnippet> layout = ChatManager.LayoutSnippets(FontAssets.MouseText.Value, textSnippets, new Vector2(infoScaleX, infoScaleY), hitbox.Width - (7 * 2)).ToList();

				foreach (Vector2 direction in ChatManager.ShadowDirections) {
					ChatManager.DrawColorCodedStringShadow(Main.spriteBatch, FontAssets.MouseText.Value, layout, new Vector2(2, 15 + 3) + hitbox.TopLeft() + direction * 1,
						Color.Black, 0f, Vector2.Zero, new Vector2(infoScaleX, infoScaleY), 1);
				}
				ChatManager.DrawColorCodedString(Main.spriteBatch, FontAssets.MouseText.Value, layout,
					new Vector2(2, 15 + 3) + hitbox.TopLeft(), 0f, Vector2.Zero, new Vector2(infoScaleX, infoScaleY), out int hoveredSnippet);

				if (hoveredSnippet > -1) {
					// because of draw order, we'll do the hover later.
					BossLogSystem.Instance.bossChecklistUI.hoveredTextSnippet = textSnippets[hoveredSnippet];
					//array[hoveredSnippet].OnHover();
					//if (Main.mouseLeft && Main.mouseLeftRelease)
					//{
					//	array[hoveredSnippet].OnClick();
					//}
				}

				float newSize = 15 + 3 + layout.LastOrDefault().Position.Y;
				if (newSize != descriptionHeight) {
					descriptionHeight = newSize;
					Height.Pixels = 15 + (2 * 3) + descriptionHeight;
					Recalculate();
				}
			}
		}
	}
}

