# Utilities

## Read the service map

Choose **View → Utilities** on the bottom bar. Start with **All systems** or select **Power**, **Water**, **Climate**, **Telecom**, **Waste** or **Maintenance**. On narrow screens the system names appear in a menu.

The map counts rooms across the tower. Click a status count to locate a room, then click again to cycle through the others. **Served (OK)** means demand is met. **Constrained (LOW)** means limited supply or pending upkeep. **Disconnected (CUT)** indicates a missing connection. **Offline (OFF)** marks unavailable equipment.

Hover over a room for its reading or select it to highlight its zone. Open **Build** for matching equipment or **Report** for the same system in Analytics. The service map remembers your choice separately from the Build filters. Close the map with **×** or choose another tower view.

![Water service above and below the pressure limit on floor 24](utility-view.png)

## Restore water to a hotel on 36F

1. Select the hotel during the morning rush. Click its utility warning to open **Analytics → Utilities**. Choose **Water** on the service map. **Trace** takes you back to the affected room.
2. Check the cause. If the branch is **Disconnected**, restore a continuous service route to the wing. If the **Source exhausted** warning appears, add a Water Pump or use a charged tank in the same pressure zone. A booster needs water at its inlet.
3. If pressure ends on **24F**, open **Build → Utilities → Water**. Choose **Pressure Booster** and point at three clear bays on **21F** in the hotel's zone. The inlet has pressure there and the pump can reach 15 levels higher, through **36F**. A pump on **25F** would have a dry inlet.
4. Check that the preview highlights the hotel. The booster delivers up to **12 m³/h** and needs up to **5 kW**. Click to spend **$2,600**. Run the clock for one game minute to finish installation, then check the hotel again. If demand still exceeds delivery, inspect the available flow and power before adding another booster.

![Pressure Booster preview showing the floors that gain water](utility-forecast.png)

## Build and connect a wing

Press **U** to open **Build → Utilities**. Choose **All** to see 38 cards across six equipment groups and [Operations](#operations). These include 30 specialist rooms, the original Utility Plant, the Public Restroom and six crew facilities. Search for **HVAC** under **All** to see all five Climate rooms. The game remembers your Build and service map filters in your local profile. Following a warning does not replace your preferences.

![Utilities catalogue with filters and room cards](utility-build.png)

- Start with a lobby on G and supported, empty bays. Staffed rooms need a route from the street lobby and back. Keep noisy machinery away from homes and hotels.
- Hover to preview service changes. Click to build or press **Escape** to cancel. Pause before building, moving or demolishing to make **Undo** available until the next edit or clock tick.
- Service zones follow continuous floors and overlapping bays between storeys. Street lobby columns carry utilities through two or three storeys. A Sky Lobby atrium interrupts a vertical run. Compare zone numbers when equipment seems to have no effect.
- A [Skybridge](SKY_TRANSFERS.md) initially carries pedestrians only. Select the completed span and choose **Connect utilities** to share a service trunk between wings. **Disconnect utilities** separates them again. One switch controls all systems on that crossing.
- Leave the space above solar arrays, collectors and relays open. Choose **Relocate** before building over them. A move charges for the replacement less the old room's salvage and keeps its reserves. A covered unit stops operating.

## Operations

Choose **Build → Utilities → Operations** for the **Security Office**, **Janitor Station**, **Maintenance Shop**, **Central Laundry**, **Recycling Center** and **Tower Service Center**. The Janitor Station is the original Service Room. Choose **Maintenance** for equipment such as the Spare Parts Store.

Star a crew card and choose **Favorites only** to show your saved crews. Your existing crew favorites carry over.

![The Operations filter and Janitor Station in Utilities](services-crews.png)

Set shifts and staffing in **Manage → Operations**. Check travel times and completed jobs in **Analytics → Services**. [Compare crew duties](SERVICES.md#send-a-crew) or [look up prices and staffing](SERVICES_REGISTRY.md#operations).

## Choose equipment

The tables show **rank**, **bays**, **purchase price** and **daily upkeep**. Each of these 30 equipment rooms occupies one storey. Wages, grid purchases at **$0.16/kWh**, fuel and supplies are separate. A kW rating measures power at an instant. A kWh reserve measures stored energy.

### Power

| Room | Rank | Bays | Build | Daily | Use |
|---|---:|---:|---:|---:|---|
| Power Connection | 1 | 4 | $2,500 | $25 | Import up to 250 kW from the live grid. |
| Battery Bank | 2 | 3 | $4,800 | $38 | Store 120 kWh at 90% charging efficiency. A full bank covers 40 kW for three hours. |
| Standby Generator | 3 | 5 | $8,300 | $115 | Supply up to 180 kW for six hours on a full tank. Provide exhaust. |
| High-Voltage Substation | 4 | 6 | $12,500 | $142 | Add up to 500 kW of grid import on G or below, within the site contract. |
| Rooftop Solar Array | 2 | 6 | $6,100 | $24 | Generate up to 90 kW in local daylight. Clouds reduce output. Unused power earns no income. |

A 60 kW shortfall still leaves 20 kW unmet with one full battery. Add generation for sustained shortages. Increasing the import limit helps only while the grid works.

### Water

| Room | Rank | Bays | Build | Daily | Use |
|---|---:|---:|---:|---:|---|
| Water Pump | 1 | 4 | $2,200 | $25 | Supply up to 24 m³/h with 24 levels of pressure. |
| Pressure Booster | 2 | 3 | $2,600 | $39 | Push up to 12 m³/h another 15 floors. Chain pumps at supplied levels. |
| Reserve Water Tank | 2 | 5 | $3,900 | $25 | Fill 40 m³ from spare potable supply. Release up to 8 m³/h locally. |
| Greywater Recycler | 4 | 5 | $7,900 | $108 | Recover up to 4.5 m³/h from 6 m³/h of used wash water. |
| Rainwater Collector | 3 | 5 | $3,500 | $31 | Collect up to 3 m³/h during local rain and retain up to 12 m³. |

Toilets and irrigation use greywater first, then rainwater, then drinking water. Reclaimed water cannot fill the potable tank.

### Climate

| Room | Rank | Bays | Build | Daily | Use |
|---|---:|---:|---:|---:|---|
| HVAC Plant | 1 | 4 | $3,100 | $40 | Provide fresh air for 150 people and up to 60 kW of temperature control. |
| Ventilation Unit | 1 | 4 | $1,650 | $26 | Supply fresh air for 180 people on a crowded floor. |
| Heat Pump Room | 3 | 5 | $6,850 | $88 | Apply 90 kW to the greater unmet need, heating or cooling. |
| Chiller Plant | 5 | 6 | $15,750 | $205 | Provide 360 kW of cooling. Leave an exhaust route. |
| Thermal Storage | 4 | 4 | $7,350 | $55 | Store spare chiller output at 90% efficiency. A full 360 kWh store delivers 90 kW for four hours with 3 kW for pumps. |

Check **Air**, **Heat** and **Cool** separately before buying equipment.

### Telecom

| Room | Rank | Bays | Build | Daily | Use |
|---|---:|---:|---:|---:|---|
| Telecom Room | 1 | 4 | $1,850 | $21 | Connect 160 endpoints and provide 2 Gbps. |
| Floor Network Cabinet | 1 | 2 | $850 | $14 | Connect up to 80 endpoints on the same floor to a shared 1 Gbps local path. |
| Fibre Exchange | 3 | 5 | $5,500 | $70 | Add up to 10 Gbps of upstream capacity within the site contract. |
| Rooftop Radio Relay | 4 | 4 | $6,800 | $69 | Back up a failed wired link at 2 Gbps. Extra relays provide redundancy. |
| Backup Server Room | 5 | 5 | $11,400 | $166 | Restore up to 200 local sessions. Full service requires 18 kW each of power and cooling. |

Add cabinets for local access and fibre for a saturated uplink. A local server still needs a working data path to its clients.

### Waste

| Room | Rank | Bays | Build | Daily | Use |
|---|---:|---:|---:|---:|---|
| Waste Collection | 1 | 4 | $1,700 | $28 | Remove 120 kg/h and buffer 240 kg locally. |
| Waste Chute Inlet | 1 | 2 | $650 | $9 | Send up to 60 kg/h down a continuous chute to collection below. |
| Trash Compactor | 2 | 4 | $3,500 | $68 | Compact 180 kg/h to one third of the original volume. The mass still needs hauling. |
| Organic Digester | 4 | 5 | $8,900 | $121 | Process 80 kg of scraps per hour using 6 kW. An hour at full load yields 24 kWh gross and 16 kg of residue. |
| Pneumatic Waste Hub | 6 | 6 | $16,900 | $210 | Connect up to 12 inlets to a basement hub handling 450 kg/h. |

A full buffer leaves bags upstream. Digester output becomes available in the next interval. The Recycling Center under **Utilities → Operations** handles recyclables.

### Maintenance

| Room | Rank | Bays | Build | Daily | Use |
|---|---:|---:|---:|---:|---|
| Maintenance Department | 1 | 4 | $2,400 | $32 | Track care for up to 12 devices. Keep a repair depot staffed for dispatch. |
| Leak Detection Station | 2 | 4 | $2,850 | $40 | Monitor up to 12 branches and cut ongoing losses by 60% while crews respond. |
| Spare Parts Store | 2 | 4 | $2,250 | $36 | Hold 20 kits. Each eligible repair uses one kit on arrival and cuts on-site work by 25%. Travel time stays the same. |
| Lift Service Workshop | 3 | 5 | $5,950 | $85 | Optional. Reduces wear on one lift bank by 25% while active. Place it on the top stop’s floor with one clear bay between the workshop and the bank. |
| Building Control Room | 5 | 6 | $13,500 | $188 | With a data link, reduce active draw on up to 20 pumps, fans or cooling devices by 8%. Budget for the controller's own power. |

Each elevator includes its own machinery room one floor above the top stop. You can run the elevator without a workshop. Each bank can use one workshop.

![Utility equipment in the tower](utility-equipment.png)

## Operate and troubleshoot

Select a unit or open **Manage → Building Health**. Check **Network** for its load, reserve, staffing, condition, daily costs and work orders. Set **Low**, **Normal** or **High** supply priority. Use **Shut down** and **Reopen** to isolate one unit. Automated rooms can still need repairs.

**Request repair** queues a technician through the service system. A staffed Maintenance Shop or Tower Service Center needs a route to the room. **Order fuel** costs $0.65 per replenished kWh and **Order kits** costs $12 per kit. Allow 30 game minutes. A delivery waits if funds or staff access are missing.

![Building Health controls for priority, repairs and relocation](utility-management.png)

Open **Analytics → Utilities** and choose a system. **Served** means the current demand is met. **Constrained** indicates a limit. **Disconnected** points to a missing path or inlet. **Offline** means the unit is unavailable. Use **Trace** to locate the problem, then check its zone, supply and status.

**Isolate grid**, **Isolate fibre** and **Isolate servers** affect the entire tower. These are live switches. Check reserves before using them and choose **Restore** when finished. Power and water govern basic room operation. Shortfalls in fresh air, heating, cooling, data, local applications and waste collection affect satisfaction.

![Utilities service map and supply switches](utility-analytics.png)

Older towers keep their rooms, balances and operating history. They retain the original capacity rules until specialist equipment, a utility link or a supply outage activates metering. New saves retain unfinished installations, shutdowns, priorities, stock, deliveries and outages. The game recalculates service zones from the tower when you load it.
