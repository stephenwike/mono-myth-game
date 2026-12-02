# Generative art tools for this work

*Note, Dec 2, 2026. Saved from a design chat while exploring Glimmer silhouettes, character art, and animation cycles.*

There isn't one tool that is best at all of this. The work is three different jobs, and they have different winners.

## Finding the look

[Midjourney](https://www.midjourney.com) is still the strongest painterly concept tool. Art-direction writeups in 2026 keep putting it first for mood, silhouette variety, and "show me five directions."

Blind "pretty picture" votes this week actually rank GPT Image 2.5 above it, with Grok Imagine close behind and Midjourney V8.2 further down. Those votes reward atmosphere, not obedience. The recent pass was almost entirely "no feet, thicker nubs, bottom stays on the ground." A conversational editor is better at that kind of correction than Midjourney.

## Locking the characters

Once a Rill, an Ember, and a Loam are approved, [Scenario](https://www.scenario.com) is the tool built for this. Train a small model on the approved images and later poses stay in that style instead of growing hands.

[Leonardo](https://leonardo.ai) is the cheaper middle if you want pose and sketch guidance without a full training setup. Flux with several reference images is the same idea if you want it in a pipeline.

## Animation cycles

A video model is the wrong tool for a cycle you would ship. Generated clips are motion studies: useful for deciding that Rill slides and Ember hops, useless as frames. These bodies are simple enough that a locked still in Spine, with squash on the body and a push on the nubs, will hold the silhouette better than any generator.

If you want generated frames, drive them with the approved silhouette as a control image (Flux or Stable Diffusion plus ControlNet), not a text prompt.

## Practical split for Mono-Myth

Keep exploring here or in Midjourney until the three silhouettes are approved, train those in Scenario, then animate the blobs by hand.
