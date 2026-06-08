# Object Aligner and Formation Tool

A lightweight and flexible Unity editor extension to easily align, distribute, and arrange GameObjects in formations.

![screenshot.png](Documentation%7E/Images/screenshot.png)

## Installation

You can install this package directly into your Unity project via the Package Manager using the Git URL:

1. Open the Package Manager window (`Window > Package Manager`).
2. Click the `+` button in the status bar (top-left corner).
3. Select **Add package from git URL...**
4. Paste the following URL:
   ```text
   https://github.com/armzni/object-aligner.git
   ```
5. Click **Add**.

## Features

- **Align Coordinates:** Snap selected GameObjects to the Min, Max, or Average coordinate along any axis (X, Y, or Z).
- **Distribute Objects:** Line up GameObjects sequentially along an axis with configurable spacing (padding).
  - Can distribute using pivots directly or automatically calculate rendering bounding boxes to space objects perfectly without clipping.
  - Sorts objects using multiple strategies: Hierarchy order, Selection order, or Axis position.
- **Formations:** Arrange selected GameObjects into a Circle formation.
  - Configurable Center Mode (Selection Average or Custom).
  - Configurable alignment plane (XY, XZ, YZ).
  - Configurable radius and starting rotation angle.
  - Automatic rotation control (Keep Original, Look At Center, or Look Away From Center).
- **Full Undo Support:** All alignment and formation operations support standard Unity Undo (`Ctrl+Z` / `Ctrl+Y`).

## Usage

1. Select multiple GameObjects in the Hierarchy or Scene view.
2. Go to **Tools > Object Aligner & Formation** from the Unity Menu.
3. Choose either the **Align & Distribute** or **Formations** tab.
4. Set your parameters and click the action button to apply changes instantly.
